using System;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Text;

namespace AppGuard.Core
{
    // Онлайн проверка на администраторска парола срещу конзолата.
    // Използва се от локалния панел EduSafe Admin: машината (с валиден device-токен)
    // пита конзолата дали подадените данни са на администратор. Така паролите на
    // собствениците не се пазят по ученическите компютри.
    public enum ServerAuthResult
    {
        Ok,           // валиден администратор
        Wrong,        // грешно потребителско име или парола
        TooMany,      // твърде много опити (конзолата throttle-ва)
        NoConnection  // няма връзка с конзолата (офлайн/грешка)
    }

    [DataContract]
    internal class VerifyAdminRequest
    {
        [DataMember(Name = "username")] public string Username;
        [DataMember(Name = "password")] public string Password;
    }

    public static class ServerClient
    {
        public static ServerAuthResult VerifyAdmin(string baseUrl, string deviceId, string deviceToken, string username, string password)
        {
            if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(deviceId) || string.IsNullOrEmpty(deviceToken))
                return ServerAuthResult.NoConnection;
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288; // TLS 1.2 + 1.3
                string url = baseUrl.TrimEnd('/') + "/api/v1/devices/" + Uri.EscapeDataString(deviceId) + "/verify-admin";
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.Timeout = 15000;
                req.ReadWriteTimeout = 15000;
                req.UserAgent = "EduSafe-Admin";
                req.Accept = "application/json";
                req.Headers["Authorization"] = "Bearer " + deviceToken;

                VerifyAdminRequest body = new VerifyAdminRequest();
                body.Username = username ?? "";
                body.Password = password ?? "";
                byte[] data = Encoding.UTF8.GetBytes(Json.Serialize(body, false));
                req.ContentType = "application/json; charset=utf-8";
                req.ContentLength = data.Length;
                using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);

                try
                {
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        return (int)resp.StatusCode == 200 ? ServerAuthResult.Ok : ServerAuthResult.Wrong;
                }
                catch (WebException wex)
                {
                    HttpWebResponse resp = wex.Response as HttpWebResponse;
                    if (resp == null) return ServerAuthResult.NoConnection; // DNS/TCP/TLS/timeout
                    using (resp)
                    {
                        if ((int)resp.StatusCode == 429) return ServerAuthResult.TooMany;
                        return ServerAuthResult.Wrong; // 401 и др.
                    }
                }
            }
            catch
            {
                return ServerAuthResult.NoConnection;
            }
        }
    }
}
