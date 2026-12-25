# RR-hosts-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-02 against the review standard, the finding, and the cited code.

The finding claims published browser gRPC fails because the ingress speaks HTTP/1.1 to an HTTP/2-only server. I'll check that claim against the cited settings and the route code.

RR-hosts-02 Uphold

The published browser path fails exactly as claimed. grpc-server listens HTTP/2 only (`appsettings.json` `Kestrel:EndpointDefaults:Protocols` = `Http2`; Development and Production do not override it, and `program.cs` never calls `ConfigureKestrel`). The published route at `ingress-resource.cs:382-383` only strips `/grpc`. It never sets `ForwarderRequestConfig`.

Aspire 17.0.2 builds that cluster as `https+http://grpc-server` because the launch profile still has both endpoints. Compose and Kubernetes then delete every `services__*` variable whose endpoint scheme is `https` (`RemoveHttpsServiceDiscoveryVariables` in both publishers). Service discovery therefore resolves the cluster to the remaining plain `http` endpoint. That matches task 312's published Kubernetes output, which contained only `services__grpc-server__http__0`.

YARP 2.3.0, the pin in `Directory.Packages.props`, sends version 2.0 with `RequestVersionOrLower` when the cluster omits `HttpRequest`. On .NET 11, `HttpConnectionPool` uses HTTP/2 for that policy only when the connection is secure. Cleartext falls through to HTTP/1.1. Kestrel then answers 400, "An HTTP/1.x request was sent to an HTTP/2 only endpoint," before `UseGrpcWeb` runs. The reviewer's scratch pair (400 with the default policy, 200 with exact HTTP/2) is the same pair.

The browser does take this hop. `web-spa/program.cs` points the WASM `grpc-server` client at the ingress origin plus `/grpc`, and `GrpcWebHandler` does not choose the proxy's outbound version. grpc defaults on in `template.json`.

The stated exceptions hold. Run mode's Development cluster is `https://grpc-server`, so ALPN selects HTTP/2. The server render path keeps `RequestVersionExact`, so the published cleartext hop stays h2c. Azure Container Apps is a different publisher and was correctly left out.

Both remedies work. Exact HTTP/2 on that cluster is the h2c pattern in the Aspire YARP readme, and it still works if a destination is https. `Http1AndHttp2` also works, because gRPC-Web is already enabled on the server.

Status: complete
