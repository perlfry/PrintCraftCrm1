using System;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace PrintCraftCrm.Services
{
    internal static class LocalApiHost
    {
        private static Process hostedProcess;
        private static readonly string ErrorLogPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrintCraftCrm", "LocalApiHostError.log");
        private static readonly object LogLock = new object();
        public static string ApiBaseUrl { get; private set; }

        public static Uri GetApiBaseUri()
        {
            Uri baseUri;
            if (!Uri.TryCreate(ApiBaseUrl, UriKind.Absolute, out baseUri) || !baseUri.IsLoopback)
                throw new InvalidOperationException("The local PrintCraft API has not been initialized. Start the CRM through Program.Main before loading workspace data.");
            return baseUri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal) ? baseUri : new Uri(baseUri.AbsoluteUri + "/");
        }

        public static void EnsureAvailable()
        {
            var configuredUrl = ConfigurationManager.AppSettings["ApiBaseUrl"];
            Uri baseUri;
            if (!Uri.TryCreate(configuredUrl, UriKind.Absolute, out baseUri))
                throw new InvalidOperationException("App.config must contain a valid ApiBaseUrl before the CRM API can be started.");
            if (!baseUri.IsLoopback)
                throw new InvalidOperationException("ApiBaseUrl must use a loopback address so CRM data stays on the local API and SQL Server.");

            var useAlternatePort = false;
            var healthUri = new Uri(baseUri, "health");
            for (var attempt = 0; attempt < 6; attempt++)
            {
                if (IsAvailable(healthUri))
                {
                    if (HasRequiredCrmRoutes(baseUri))
                    {
                        ApiBaseUrl = baseUri.AbsoluteUri;
                        return;
                    }
                    useAlternatePort = true;
                    break;
                }
                if (IsLocalPortInUse(baseUri))
                {
                    useAlternatePort = true;
                    break;
                }
                Thread.Sleep(500);
            }

            if (useAlternatePort)
            {
                baseUri = GetAlternateLocalAddress();
                healthUri = new Uri(baseUri, "health");
            }
            ApiBaseUrl = baseUri.AbsoluteUri;

            var apiExecutable = FindApiExecutable();
            if (apiExecutable == null)
                throw new InvalidOperationException("The local PrintCraft API is not running and its built executable could not be found. Build PrintCraft.api or start it with the CRM.");

            var startInfo = new ProcessStartInfo
            {
                FileName = apiExecutable,
                WorkingDirectory = Path.GetDirectoryName(apiExecutable),
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.EnvironmentVariables["ASPNETCORE_ENVIRONMENT"] = "Development";
            startInfo.EnvironmentVariables["ASPNETCORE_URLS"] = baseUri.GetLeftPart(UriPartial.Authority);

            try
            {
                hostedProcess = Process.Start(startInfo);
                if (hostedProcess == null) throw new InvalidOperationException("The local PrintCraft API process could not be started.");
                hostedProcess.OutputDataReceived += delegate(object sender, DataReceivedEventArgs eventArgs) { if (!string.IsNullOrWhiteSpace(eventArgs.Data)) WriteLog("API: " + eventArgs.Data); };
                hostedProcess.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs eventArgs) { if (!string.IsNullOrWhiteSpace(eventArgs.Data)) WriteLog("API error: " + eventArgs.Data); };
                hostedProcess.BeginOutputReadLine();
                hostedProcess.BeginErrorReadLine();

                for (var attempt = 0; attempt < 120; attempt++)
                {
                    if (IsAvailable(healthUri) && HasRequiredCrmRoutes(baseUri)) return;
                    if (hostedProcess.HasExited) break;
                    Thread.Sleep(500);
                }

                var exitMessage = hostedProcess.HasExited ? "The PrintCraft API process exited before it became ready." : "The PrintCraft API did not become ready within 60 seconds.";
                throw new InvalidOperationException(exitMessage + " Check " + ErrorLogPath + " for startup details.");
            }
            catch (Exception exception)
            {
                WriteError(exception);
                Stop();
                throw new InvalidOperationException("The PrintCraft API is unavailable. " + exception.Message, exception);
            }
        }

        private static bool HasRequiredCrmRoutes(Uri baseUri)
        {
            return RouteSupportsGet(baseUri, "api/frontdesk/client-profiles/tiers")
                && RouteSupportsGet(baseUri, "api/admin/branches?adminUserId=0")
                && RouteSupportsGet(baseUri, "api/branchmanager/equipment/incidents");
        }

        private static bool RouteSupportsGet(Uri baseUri, string relativePath)
        {
            try
            {
                var request = (HttpWebRequest)WebRequest.Create(new Uri(baseUri, relativePath));
                request.Method = "GET";
                request.Timeout = 2000;
                request.ReadWriteTimeout = 2000;
                using (var response = (HttpWebResponse)request.GetResponse())
                    return response.StatusCode != HttpStatusCode.NotFound && response.StatusCode != HttpStatusCode.MethodNotAllowed;
            }
            catch (WebException exception)
            {
                var response = exception.Response as HttpWebResponse;
                if (response == null) return false;
                using (response)
                    return response.StatusCode != HttpStatusCode.NotFound && response.StatusCode != HttpStatusCode.MethodNotAllowed;
            }
        }

        private static Uri GetAlternateLocalAddress()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return new Uri("http://127.0.0.1:" + port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/");
        }

        private static bool IsLocalPortInUse(Uri baseUri)
        {
            foreach (var address in Dns.GetHostAddresses(baseUri.Host))
            {
                var listener = new TcpListener(address, baseUri.Port);
                try
                {
                    listener.Start();
                }
                catch (SocketException)
                {
                    return true;
                }
                finally
                {
                    listener.Stop();
                }
            }
            return false;
        }

        public static void Stop()
        {
            var process = hostedProcess;
            hostedProcess = null;
            if (process == null) return;

            try
            {
                if (!process.HasExited)
                {
                    process.Kill();
                    process.WaitForExit(5000);
                }
            }
            catch (InvalidOperationException exception) { WriteError(exception); }
            catch (System.ComponentModel.Win32Exception exception) { WriteError(exception); }
            finally { process.Dispose(); }
        }

        private static bool IsAvailable(Uri healthUri)
        {
            try
            {
                var request = (HttpWebRequest)WebRequest.Create(healthUri);
                request.Method = "GET";
                request.Timeout = 1500;
                request.ReadWriteTimeout = 1500;
                using (var response = (HttpWebResponse)request.GetResponse()) return response.StatusCode == HttpStatusCode.OK;
            }
            catch (WebException exception)
            {
                if (exception.Response == null) return false;
                exception.Response.Dispose();
                return true;
            }
        }

        private static string FindApiExecutable()
        {
            var outputDirectory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            var directory = outputDirectory;
            var preferredConfiguration = outputDirectory.Parent == null ? null : outputDirectory.Parent.Name;
            while (directory != null)
            {
                var projectDirectory = Path.Combine(directory.FullName, "PrintCraft.api");
                if (!string.IsNullOrWhiteSpace(preferredConfiguration))
                {
                    var preferredCandidate = Path.Combine(projectDirectory, "bin", preferredConfiguration, "net10.0", "PrintCraft.api.exe");
                    if (File.Exists(preferredCandidate)) return preferredCandidate;
                }

                string newestCandidate = null;
                var newestWriteTime = DateTime.MinValue;
                foreach (var configuration in new[] { "Debug", "Release" })
                {
                    if (string.Equals(configuration, preferredConfiguration, StringComparison.OrdinalIgnoreCase)) continue;
                    var candidate = Path.Combine(projectDirectory, "bin", configuration, "net10.0", "PrintCraft.api.exe");
                    if (!File.Exists(candidate)) continue;
                    var writeTime = File.GetLastWriteTimeUtc(candidate);
                    if (writeTime <= newestWriteTime) continue;
                    newestCandidate = candidate;
                    newestWriteTime = writeTime;
                }
                if (newestCandidate != null) return newestCandidate;
                directory = directory.Parent;
            }
            return null;
        }

        private static void WriteError(Exception exception)
        {
            WriteLog(exception.ToString());
        }

        private static void WriteLog(string message)
        {
            try
            {
                lock (LogLock)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(ErrorLogPath));
                    File.AppendAllText(ErrorLogPath, DateTime.UtcNow.ToString("o") + " " + message + Environment.NewLine);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
