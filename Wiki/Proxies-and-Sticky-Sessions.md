# Proxies and sticky sessions

A proxy is a server that stands in front of the application. The browser talks to the proxy, and the proxy passes everything on. People use one for
HTTPS certificates, to serve several applications from one address, and to spread the visitors over several servers. nginx, Traefik and HAProxy are
well-known ones.

[Live comments](Live-Comments.md) need a little more from a proxy than ordinary pages do. This page says what, with settings to copy. Without a proxy,
for example on your own computer, you need nothing from it.

- [What the proxy has to do](#what-the-proxy-has-to-do)
- [Tell LetsMeet about the proxy](#tell-letsmeet-about-the-proxy)
- [What sticky sessions are](#what-sticky-sessions-are)
- [Check that it works](#check-that-it-works)
- [In detail](#in-detail): [nginx](#nginx), [Traefik](#traefik), [HAProxy](#haproxy), [IIS](#iis)
- [Sources](#sources)

## What the proxy has to do

| | Why |
|---|---|
| Serve HTTPS, best with HTTP/2 | the sign-in at a provider needs HTTPS. With HTTP/1.1, a browser opens only six connections to an address at a time, and open pages with live comments can use them up |
| Pass on `Upgrade` and `Connection` | the browser asks with them for a WebSocket, the best kind of live connection |
| Wait at least 100 seconds when nothing is said | a question in long polling is open for up to 90 seconds |
| Pass on answers below `/hubs/` at once, without collecting them | the answer of a live connection is never complete |
| Accept uploads of a little more than 10 MB | `PhotoSettings:MaxUploadSize` is `10mb` as shipped |
| Set `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host` | LetsMeet learns from them who the visitor is and which address they used |
| With several servers: sticky sessions, and the question `/health/ready` | see [below](#what-sticky-sessions-are) |

If something is missing for the live connection, comments still work. The page says "Reconnecting" and gets new ones every few seconds.

## Tell LetsMeet about the proxy

Behind a proxy, every request seems to come from the proxy, and with plain HTTP. The proxy adds the three headers named above. Anybody can write such
headers, so LetsMeet believes them only from proxies that you name.

| Setting | Type | Default | Description |
|---|---|---|---|
| `HttpSettings:PublicUrl` | address | empty | The address people type into the browser, for example `https://letsmeet.example.com`. Links in mails and the return address for Microsoft, Google and Okta begin with it. Empty: the address of each request |
| `HttpSettings:TrustedProxies` | list of IP addresses or ranges | empty | The proxies whose headers are believed. A range must contain proxies only, because every computer in it can claim to be any visitor |

As environment variables. The number at the end counts the entries of the list, from 0:

```
HttpSettings__PublicUrl=https://letsmeet.example.com
HttpSettings__TrustedProxies__0=10.20.30.4
```

Both apply after a restart.

If the proxy runs on the same computer, its address is `127.0.0.1`. LetsMeet does not believe that one by itself either.

Without `TrustedProxies`, all visitors look like one person to LetsMeet. The limits for wrong passwords then count for all of them together, and one
visitor can lock out the others.

## What sticky sessions are

With several servers, the proxy decides for each request which one gets it. For pages, any of them will do. A live connection is different. It begins
on one server, and only this server knows it. It is like a cloakroom ticket: you get number 42 at one counter, and at another counter nobody can do
anything with it.

![Without sticky sessions the second request reaches a server that does not know the connection](diagrams/sticky-sessions.png)

Sticky sessions means that the proxy sends a browser to the same server every time. It gives the browser a small cookie, which says for example
"server 1", and reads it at the next request. When that server stops, the proxy picks another one.

| Your installation | Sticky sessions |
|---|---|
| One server | not needed |
| Several servers | needed, also with Redis |
| Several servers, and only WebSockets is on | not needed, see [WebSockets only](#websockets-only) |

## Check that it works

1. Open an activity through the proxy, with the developer tools of the browser (F12) on the tab "Network". The request `comments` should have the
   status 101, which means WebSockets.
2. Leave the page alone for two minutes. The same request should still be open.
3. Add a photo of nearly 10 MB on your page.
4. With several servers: switch WebSockets off for a test (`CommentSettings__Transports__WebSockets=false`) and look again. The other two transports
   make several requests, so they show whether sticky sessions work. There must be no 404 below `/hubs/`.
5. Look into the log. "Forwarded headers from ... are ignored" names a proxy that is missing in `TrustedProxies`.

## In detail

### WebSockets only

The browser usually asks the server first which transports it has (`negotiate`), and then opens one. The second request must reach the same server.
When `CommentSettings:Transports:ServerSentEvents` and `:LongPolling` are `false`, the browser leaves out the question and opens the WebSocket at
once. That is a single request, and any server can take it.

The price is that there is no second choice. A person whose network does not let WebSockets through gets new comments every 5 seconds, not at
once. Take this way when your proxy cannot do sticky sessions.

### nginx

For one application server. In the `http` block:

```nginx
map $http_upgrade $connection_upgrade {
    default upgrade;
    ''      close;
}

upstream letsmeet {
    server 10.20.30.11:8080;
}

server {
    listen 443 ssl;
    http2 on;
    server_name letsmeet.example.com;

    ssl_certificate     /etc/nginx/certs/letsmeet.crt;
    ssl_certificate_key /etc/nginx/certs/letsmeet.key;

    client_max_body_size 11m;

    proxy_http_version 1.1;
    proxy_set_header Host              $host;
    proxy_set_header X-Forwarded-For   $proxy_add_x_forwarded_for;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-Host  $host;
    proxy_set_header Upgrade           $http_upgrade;
    proxy_set_header Connection        $connection_upgrade;

    location / {
        proxy_pass http://letsmeet;
    }

    location /hubs/ {
        proxy_pass http://letsmeet;
        proxy_buffering off;
        proxy_read_timeout 100s;
    }
}
```

Keep the `proxy_set_header` lines in the `server` block. A `location` that has a line of this kind takes over none of those above it.

**Several servers.** With nginx 1.29.6 or later:

```nginx
upstream letsmeet {
    zone letsmeet 64k;
    server 10.20.30.11:8080;
    server 10.20.30.12:8080;
    sticky cookie letsmeet-server httponly secure samesite=lax path=/;
}
```

With an older version, write `ip_hash;` in place of the `sticky` line. It keeps a visitor on a server by the IP address. Everybody in one office then
lands on the same server.

The free version of nginx does not ask `/health/ready`. It notices that a server is gone when a request to it fails, and then takes the next one.

### Traefik

Traefik passes WebSockets on, does not hold answers back and sets the forwarded headers, all without a setting. These are the labels for a container
in a compose file, with an entry point `websecure` and a certificate resolver `letsencrypt` that you have set up in Traefik:

```yaml
services:
  letsmeet:
    labels:
      - traefik.enable=true
      - traefik.http.routers.letsmeet.rule=Host(`letsmeet.example.com`)
      - traefik.http.routers.letsmeet.entrypoints=websecure
      - traefik.http.routers.letsmeet.tls.certresolver=letsencrypt
      - traefik.http.services.letsmeet.loadbalancer.server.port=8080
      # For several servers: the sticky cookie, and the question which servers are ready.
      - traefik.http.services.letsmeet.loadbalancer.sticky.cookie=true
      - traefik.http.services.letsmeet.loadbalancer.sticky.cookie.name=letsmeet-server
      - traefik.http.services.letsmeet.loadbalancer.sticky.cookie.httpOnly=true
      - traefik.http.services.letsmeet.loadbalancer.sticky.cookie.secure=true
      - traefik.http.services.letsmeet.loadbalancer.sticky.cookie.sameSite=lax
      - traefik.http.services.letsmeet.loadbalancer.healthcheck.path=/health/ready
      - traefik.http.services.letsmeet.loadbalancer.healthcheck.interval=2s
      - traefik.http.services.letsmeet.loadbalancer.healthcheck.timeout=2s
```

The entry point ends a request that takes longer than 60 seconds to arrive. For large photos over a slow line, raise
`entryPoints.websecure.transport.respondingTimeouts.readTimeout`, for example to `300s`. If another proxy stands in front of Traefik, name it in
`entryPoints.websecure.forwardedHeaders.trustedIPs`. Otherwise Traefik throws its headers away.

### HAProxy

```haproxy
defaults
    mode http
    timeout connect 5s
    timeout http-request 10s
    timeout client  100s
    timeout server  100s
    timeout tunnel  1h

frontend https
    bind :443 ssl crt /etc/haproxy/certs/letsmeet.pem alpn h2,http/1.1
    http-request set-header X-Forwarded-Proto https
    http-request set-header X-Forwarded-Host %[req.hdr(Host)]
    default_backend letsmeet

backend letsmeet
    balance leastconn
    option forwardfor
    option redispatch
    option httpchk
    http-check send meth GET uri /health/ready ver HTTP/1.1 hdr Host letsmeet.example.com
    cookie letsmeet-server insert indirect nocache httponly secure attr "SameSite=Lax"
    server s1 10.20.30.11:8080 check inter 2s fall 2 cookie s1
    server s2 10.20.30.12:8080 check inter 2s fall 2 cookie s2
```

`timeout tunnel` takes the place of the two above it once a WebSocket is open. For one server, leave out the line `cookie letsmeet-server`, the second
`server` line and `cookie s1`.

### IIS

IIS is the web server of Windows. It passes requests on with two additions from Microsoft. This is for one server, with LetsMeet on the same computer:

1. Install [URL Rewrite](https://www.iis.net/downloads/microsoft/url-rewrite) and
   [Application Request Routing](https://www.iis.net/downloads/microsoft/application-request-routing). Also add the part "WebSocket Protocol" of IIS.
   On Windows Server, this does it:

   ```powershell
   Install-WindowsFeature Web-WebSockets
   ```

2. In the IIS Manager, click the server, then Application Request Routing Cache > Server Proxy Settings, and set:

   | Field | Value | Why |
   |---|---|---|
   | Enable proxy | on | without it, IIS passes nothing on |
   | Time-out (seconds) | at least 100 | a question in long polling waits for up to 90 seconds |
   | Reverse rewrite host in response headers | off | otherwise IIS changes the address when a sign-in sends the browser to another site |
   | Response buffer threshold (KB) | 0 | otherwise IIS holds back Server-Sent Events |

   Leave `X-Forwarded-For` in the field for the client IP address.
3. Click the server again, then URL Rewrite > View Server Variables, and add `HTTP_X_FORWARDED_PROTO` and `HTTP_X_FORWARDED_HOST`. IIS lets a rule
   set only the names on this list.
4. Make a website with an empty folder of its own. Give it one binding: `https`, port 443, your name and your certificate.
5. Put a file `web.config` into this folder:

   ```xml
   <configuration>
     <system.webServer>
       <rewrite>
         <rules>
           <rule name="LetsMeet" stopProcessing="true">
             <match url="(.*)" />
             <serverVariables>
               <set name="HTTP_X_FORWARDED_PROTO" value="https" />
               <set name="HTTP_X_FORWARDED_HOST" value="{HTTP_HOST}" />
             </serverVariables>
             <action type="Rewrite" url="http://127.0.0.1:5300/{R:1}" />
           </rule>
         </rules>
       </rewrite>
     </system.webServer>
   </configuration>
   ```

6. In LetsMeet, set `HttpSettings:PublicUrl` to your address and `HttpSettings:TrustedProxies` to `127.0.0.1`.

IIS accepts uploads of up to about 28 MB as installed, which is enough. For several servers, take one of the three proxies above.

### Two proxies in a row

Each proxy needs the values from [the table above](#what-the-proxy-has-to-do), and each adds the address it sees to the end of `X-Forwarded-For`.
LetsMeet reads the list from the end and stops at the first address that is not in `TrustedProxies`: that is the visitor. So enter the addresses of
all your proxies.

### Faults and what they look like

| What you see | Where to look |
|---|---|
| Nobody gets WebSockets | the proxy does not pass on `Upgrade` and `Connection` |
| "Reconnecting" after the same time again and again, for example 60 seconds | a time value of the proxy is too short |
| "Reconnecting" comes and goes, with `404` below `/hubs/comments` | sticky sessions are missing |
| `403` for `/hubs/comments` or when you save something | `PublicUrl` is wrong or missing, or the proxy is not in `TrustedProxies` |
| Everybody has to wait after a few wrong passwords of one person | the proxy is not in `TrustedProxies` |
| A photo is refused with `413`, although it is smaller than `MaxUploadSize` | the limit of the proxy, `client_max_body_size` in nginx |
| The start stops and names `LoginSettings:Windows` | the Windows sign-in and a proxy do not go together, see [Windows sign-in and proxies](Sign-In.md#windows-sign-in-and-proxies) |

## Sources

- [Hosting and scaling SignalR](https://learn.microsoft.com/aspnet/core/signalr/scale): when sticky sessions are needed, and settings for proxies
- [ASP.NET Core behind a proxy](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer): the forwarded headers
- nginx: [WebSockets](https://nginx.org/en/docs/http/websocket.html), [proxy settings](https://nginx.org/en/docs/http/ngx_http_proxy_module.html),
  [groups of servers and `sticky`](https://nginx.org/en/docs/http/ngx_http_upstream_module.html)
- Traefik: [services](https://doc.traefik.io/traefik/reference/routing-configuration/http/load-balancing/service/),
  [entry points](https://doc.traefik.io/traefik/reference/install-configuration/entrypoints/)
- HAProxy: [configuration manual](https://www.haproxy.org/download/3.2/doc/configuration.txt)
- IIS: [URL Rewrite and Application Request Routing](https://learn.microsoft.com/iis/extensions/url-rewrite-module/reverse-proxy-with-url-rewrite-v2-and-application-request-routing),
  [headers in URL Rewrite](https://learn.microsoft.com/iis/extensions/url-rewrite-module/setting-http-request-headers-and-iis-server-variables)
