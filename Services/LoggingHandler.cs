using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace skytech_front.Services
{
    public class LoggingHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, 
            CancellationToken cancellationToken)
        {
            // request logu
            var header = "─────────────────────────────────";
            var requestLog = $"request  : {request.Method} {request.RequestUri}";
            var timeLog = $"time  : {DateTime.Now:HH:mm:ss}";
            
            Console.WriteLine(header);
            Console.WriteLine(requestLog);
            Console.WriteLine(timeLog);
            
            System.IO.File.AppendAllLines("skytech_run.log", new[] { header, requestLog, timeLog });

            // send request
            var response = await base.SendAsync(request, cancellationToken);

            // response logu
            var responseLog = $"response  : {(int)response.StatusCode} {response.StatusCode}";
            Console.WriteLine(responseLog);
            System.IO.File.AppendAllText("skytech_run.log", responseLog + Environment.NewLine);

            // content read
            var content = await response.Content.ReadAsStringAsync();
            var contentLog = $"content   : {content.Substring(0, Math.Min(200, content.Length))}...";
            Console.WriteLine(contentLog);
            System.IO.File.AppendAllText("skytech_run.log", contentLog + Environment.NewLine);
            System.IO.File.AppendAllText("skytech_run.log", "─────────────────────────────────" + Environment.NewLine);

            Console.WriteLine("─────────────────────────────────");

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