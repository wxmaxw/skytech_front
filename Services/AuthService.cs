using System;
using System.Net.Http;
using System.Threading.Tasks;
using Refit;
using Newtonsoft.Json;

namespace skytech_front.Services
{
    public class AuthService
    {
        private const string Host = "https://platform2.enerclever.com/capi";
        private string? _jwtToken;
        private readonly string _refreshToken = "eyJhbGciOiJodHRwOi8vd3d3LnczLm9yZy8yMDAxLzA0L3htbGRzaWctbW9yZSNobWFjLXNoYTUxMiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dzLzIwMDgvMDYvaWRlbnRpdHkvY2xhaW1zL3NlcmlhbG51bWJlciI6IjIwMiIsImh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd3MvMjAwOC8wNi9pZGVudGl0eS9jbGFpbXMvcm9sZSI6WyJDdXN0b21lckFwaVVzZXIiLCJBZG1pbiIsIkFwaSIsIlN0YW5kYXJ0Il0sIkN1c3RvbWVySWQiOiIxMzQiLCJJc1N5c3RlbUFkbWluIjoiRmFsc2UiLCJUb2tlblR5cGUiOiJTZXNzaW9uVG9rZW4iLCJleHAiOjE3NzYxNjQ3NjIsImlzcyI6IkVuZXJjbGV2ZXJDdXN0b21lckFwaSIsImF1ZCI6IkVuZXJjbGV2ZXJDbGllbnRzIn0.mttjbudS8OdFJsWT1U8sftxdzocIwzyyAfGuX8_3FO_fVShXxJZ5IGmdihv6B_jmDZVfmDmZs2gbdiNHQDuh3A";
        private IEnercleverApi? _apiInstance;

        public async Task<string> EnsureAuthenticated()
        {
            Console.WriteLine("[AUTH] EnsureAuthenticated çağrıldı");
    
            if (!string.IsNullOrEmpty(_jwtToken))
            {
                Console.WriteLine("[AUTH] Token zaten var, tekrar istek atılmıyor");
                return _jwtToken;
            }

            try
            {
                // İlk login isteği için de loglama handler'ı kullan
                var loginHandler = new LoggingHandler { InnerHandler = new HttpClientHandler() };
                var loginClient = new HttpClient(loginHandler)
                {
                    BaseAddress = new Uri(Host),
                    Timeout = TimeSpan.FromSeconds(30)
                };
                var api = RestService.For<IEnercleverApi>(loginClient);
                var rawToken = await api.GetJwtToken($"Bearer {_refreshToken}");
                
                if (string.IsNullOrEmpty(rawToken)) throw new Exception("API returned empty token.");

                // Robust unquoting with Newtonsoft
                try {
                    _jwtToken = JsonConvert.DeserializeObject<string>(rawToken) ?? rawToken.Trim('"');
                } catch {
                    _jwtToken = rawToken.Trim('"', ' ', '\n', '\r');
                }
                
                Console.WriteLine($"[AUTH_DEBUG] JWT Length: {_jwtToken.Length}");
                Console.WriteLine($"[AUTH_DEBUG] JWT Start: {_jwtToken.Substring(0, Math.Min(10, _jwtToken.Length))}...");
                
                // Initialize cached API with standard settings
                var handler = new AuthHeaderHandler(_jwtToken) { InnerHandler = new HttpClientHandler() };
                _apiInstance = RestService.For<IEnercleverApi>(new HttpClient(handler)
                {
                    BaseAddress = new Uri(Host),
                    Timeout = TimeSpan.FromSeconds(60) // Increased to 60s for stability
                });

                return _jwtToken;
            }
            catch (ApiException apiEx)
            {
                Console.WriteLine($"[AUTH_ERROR] Code: {apiEx.StatusCode}, Content: {apiEx.Content}");
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AUTH_ERROR] Generic: {ex.Message}");
                throw;
            }
        }

        public IEnercleverApi GetApi()
        {
            return _apiInstance ?? throw new InvalidOperationException("API not initialized. Call EnsureAuthenticated first.");
        }
    }

    public class AuthHeaderHandler : DelegatingHandler
    {
        private readonly string _token;

        public AuthHeaderHandler(string token)
        {
            _token = token;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            System.Threading.CancellationToken cancellationToken)
        {
            // Token'ı ekle
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);

            // request logu
            var header = "─────────────────────────────────────────";
            var requestLog = $"request : {request.Method} {request.RequestUri}";
            var timeLog = $"time : {DateTime.Now:HH:mm:ss}";
            
            Console.WriteLine(header);
            Console.WriteLine(requestLog);
            Console.WriteLine(timeLog);
            
            System.IO.File.AppendAllLines("skytech_run.log", new[] { header, requestLog, timeLog });

            // send request
            var response = await base.SendAsync(request, cancellationToken);

            // response logu
            var responseLog = $"response : {(int)response.StatusCode} {response.StatusCode}";
            Console.WriteLine(responseLog);
            System.IO.File.AppendAllText("skytech_run.log", responseLog + Environment.NewLine);

            // content read
            var content = await response.Content.ReadAsStringAsync();
            var contentLog = $"content : {content.Substring(0, Math.Min(200, content.Length))}...";
            Console.WriteLine(contentLog);
            System.IO.File.AppendAllText("skytech_run.log", contentLog + Environment.NewLine);
            System.IO.File.AppendAllText("skytech_run.log", "─────────────────────────────────────────" + Environment.NewLine);

            Console.WriteLine("─────────────────────────────────────────");

            // İçeriği geri koy ki Refit okuyabilsin
            response.Content = new StringContent(
                content,
                System.Text.Encoding.UTF8,
                response.Content.Headers.ContentType?.MediaType ?? "application/json"
            );

            return response;
        }
    }
}
