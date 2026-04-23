using System.Net;
using System.Text;
using System.Text.Json;
using System.Management;
using System.Diagnostics.Contracts;

namespace HTTPServerMyHost
{
    public class Program
    {
        static async Task Main(string[] args)
        {
            using HttpListener listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:8080/");
            listener.Start();
            Console.WriteLine("Server is running on http://localhost:8080/.\nWaiting for clients...");

            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };

            try
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    HttpListenerContext context = await listener.GetContextAsync();


                    _ = Task.Run(() => HandleRequestAsync(context));
                }
            }
            catch (HttpListenerException) when (cts.Token.IsCancellationRequested)
            {
                //Ignore
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                listener.Stop();
                Console.WriteLine("Server stopped");
            }
        }

        private static async Task HandleRequestAsync(HttpListenerContext context)
        {
            try
            {
                string path = context.Request.Url!.AbsolutePath;
                Console.WriteLine($"$New request: {context.Request.Url}");

                string responseString = "";
                string cpu = "", gpu = "", ram = "";
                if (path == "/pc_data")
                {
                    cpu = GetWmiProperty("Win32_Processor", "Name");
                    gpu = GetWmiProperty("Win32_VideoController", "Name");
                    string bytes = GetWmiProperty("Win32_PhysicalMemory", "Capacity");
                    ram = $"{Math.Round(double.Parse(bytes) / (1024 * 1024 * 1024), 2)} GB";
                }

                switch (path)
                {
                    case "/":
                        responseString = "<a href=\"http://localhost:8080/autobiography\">Authobiography</a><br>" +
                                        "<a href=\"http://localhost:8080/fav_countries\">Favorite Countries</a><br>" +
                                        "<a href=\"http://localhost:8080/pc_data\">PC Data</a>";
                        break;
                    case "/autobiography":
                        responseString = "<a href=\"http://localhost:8080/autobiography\">Authobiography</a><br>" +
                                        "<a href=\"http://localhost:8080/fav_countries\">Favorite Countries</a><br>" +
                                        "<a href=\"http://localhost:8080/pc_data\">PC Data</a><br><br>" +
                                        "<p>My name is Daniil Dubrovin, I am 17 years old and I am a student in ItStep Academy!</p>";
                        break;
                    case "/fav_countries":
                        responseString = "<a href=\"http://localhost:8080/autobiography\">Authobiography</a><br>" +
                                        "<a href=\"http://localhost:8080/fav_countries\">Favorite Countries</a><br>" +
                                        "<a href=\"http://localhost:8080/pc_data\">PC Data</a><br><br>" +
                                        "<p>My favorite countries are: </p><br>" +
                                        "<p>1. Japan </p><br>" +
                                        "<p>2. Kanada </p><br>" +
                                        "<p>3. United Kingdom</p>";
                        break;
                    case "/pc_data":
                        responseString = "<a href=\"http://localhost:8080/autobiography\">Authobiography</a><br>" +
                                        "<a href=\"http://localhost:8080/fav_countries\">Favorite Countries</a><br>" +
                                        "<a href=\"http://localhost:8080/pc_data\">PC Data</a><br><br>" +
                                        "<p>My PC data is: </p><br>" +
                                        $"<p>CPU: {cpu}</p><br>" +
                                        $"<p>GPU: {gpu}</p><br>" +
                                        $"<p>RAM: {ram}</p><br>";
                        break;
                }

                byte[] data;

                using HttpListenerResponse response = context.Response;

                if (path == "/pc_data")
                {
                    var pcData = new
                    {
                        CPU = cpu,
                        GPU = gpu,
                        RAM = ram
                    };
                    string jsonString = JsonSerializer.Serialize(pcData);
                    data = Encoding.UTF8.GetBytes(jsonString);
                    response.ContentType = "application/json; charset=utf-8";
                }
                else
                {
                    data = Encoding.UTF8.GetBytes(responseString);
                    response.ContentType = "text/html; charset=utf-8";
                }

                response.ContentLength64 = data.Length;
                await response.OutputStream.WriteAsync(data, 0, data.Length);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }

        private static string GetWmiProperty(string wmiClass, string propertyName)
        {
            string result = "";

            try
            {
                using (var searcher = new ManagementObjectSearcher($"SELECT {propertyName} FROM {wmiClass}"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        result = obj[propertyName].ToString();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            return result;
        }
    }
}
