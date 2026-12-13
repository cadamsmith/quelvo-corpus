<%@ WebHandler Language="C#" Class="QuelvoProbe" %>
// CI-only handler copied into a published site by enable-recorder.ps1, never part of an app. It makes the request
// and response shapes that the synthetic apps do not: a JSON body the app reads (disposing the stream or not, buffered
// or bufferless) or never reads, TransmitFile and WriteFile, repeated headers, a mid-response flush and a body over the recorder's
// cap. It also makes what the scrubber must handle (quelvo ADR 0023): a form post read through Request.Form, a JSON
// response with a token in it, and a session. Compiled by ASP.NET at first request, so it keeps to C# 5.
using System;
using System.IO;
using System.Text;
using System.Web;
using System.Web.SessionState;

public class QuelvoProbe : IHttpHandler, IRequiresSessionState
{
    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        var request = context.Request;
        var response = context.Response;
        response.ContentType = "text/plain; charset=utf-8";
        var file = context.Server.MapPath("~/QuelvoProbe.txt");

        switch (request.QueryString["mode"])
        {
            case "echo":
                // Reads the body to the end, as an app would, before the recorder looks at it at EndRequest.
                using (var reader = new StreamReader(request.InputStream, Encoding.UTF8))
                {
                    response.Write("echo:" + reader.ReadToEnd());
                }
                break;
            case "read-keep":
                // Reads to the end without disposing the stream, as MVC 5's JsonValueProviderFactory does.
                response.Write("read-keep:" + new StreamReader(request.InputStream, Encoding.UTF8).ReadToEnd());
                break;
            case "ignore":
                // Never touches the body: the recorder is the first to read it.
                response.Write("ignored");
                break;
            case "buffered":
                // Web API 2's read path on IIS: GetBufferedInputStream, disposed when the request ends.
                using (var reader = new StreamReader(request.GetBufferedInputStream(), Encoding.UTF8))
                {
                    response.Write("buffered:" + reader.ReadToEnd());
                }
                break;
            case "bufferless":
                using (var reader = new StreamReader(request.GetBufferlessInputStream(), Encoding.UTF8))
                {
                    response.Write("bufferless:" + reader.ReadToEnd());
                }
                break;
            case "transmit":
                response.TransmitFile(file);
                break;
            case "writefile":
                response.WriteFile(file);
                break;
            case "headers":
                response.AppendHeader("X-Probe", "one");
                response.AppendHeader("X-Probe", "two");
                response.Cookies.Add(new HttpCookie("probe-a", "1"));
                response.Cookies.Add(new HttpCookie("probe-b", "2"));
                response.Write("headers");
                break;
            case "flush":
                response.Write("first|");
                response.Flush();
                response.Write("second");
                break;
            case "form":
                // Reads the form as MVC and Web Forms do. Never echoes the secret fields, so only the request holds them.
                response.Write("form:" + request.Form.Count + ":" + request.Form["Quantity"]);
                break;
            case "token":
                response.ContentType = "application/json; charset=utf-8";
                response.Write("{\"access_token\":\"PROBE-ACCESS-1\",\"expires_in\":3600,\"user\":\"probe-person@example.invalid\"}");
                break;
            case "session":
                context.Session["probe"] = "1";
                response.Write("session");
                break;
            case "large":
                // 2 MiB of 'x', twice the recorder's default cap.
                response.Write(new string('x', 2 * 1024 * 1024));
                break;
            default:
                response.Write("ok");
                break;
        }
    }
}
