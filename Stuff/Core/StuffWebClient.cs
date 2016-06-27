using System;
using System.Net;

namespace Stuff.Core
{
    class StuffWebClient : WebClient
    {
        protected override WebRequest GetWebRequest(Uri address)
        {
            var request = (HttpWebRequest) WebRequest.Create(address);
            request.AllowAutoRedirect = true;
            request.UserAgent = "stuff";
            return request;
        }
    }
}