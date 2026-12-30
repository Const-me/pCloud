A straightforward implementation of the API documented at https://docs.pcloud.com/
The library consumes binary protocol, because I don’t like neither JSON nor HTTP too much.
TLS traffic encryption is supported.

The APIs uses async-await a lot.
You can send multiple requests over the same connection, they will be pipelined i.e. the client will send several requests, then start waiting for their responses.
The maximum in-flight requests count is limited to 8.
The public API is thread safe.

You may want to change `Authentication.deviceInfoString` public field to the name of your app.
The default value is derived from `[AssemblyProduct]` and version attributes of your application.

The library doesn’t support 100% of the API, only a subset of it: directory operations like create/rename/move/list, file operations like upload/download/checksums, upload links, and a few more requests.
Feel free to fork and implement whatever extra you need.

Around November 2026, pcloud deprecated password authentication.
The only way to authenticate is now [OAuth 2.0](https://docs.pcloud.com/methods/oauth_2.0/authorize.html).

I can’t share my own app ID and app secret keys because when I created them I specified my app will only have a single user.
To use RPC endpoints which require authentication, 
please create your own application at https://docs.pcloud.com/my_apps/. When I did that, it took a few days to approve.

Once approved, that page will show you “Client ID” and “Client secret” magic strings.
This library calls client ID from that page `appId`, client secret `appSecret`. Here’s the workflow how to use authenticated subset of this library.

1. Call `Authentication.authUrl` function, open the URL in a web browser.
2. Create unauthenticated session, call `Authentication.authToken` function to convert single-use access code into access token.
3. Save the access token somewhere, ideally in a password manager.
4. Once you have the access token, you can create authenticated sessions by supplying that token into the 3-rd argument of `Connection.open` factory function.