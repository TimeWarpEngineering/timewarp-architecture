# RR-hosts-07 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-07 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding says the ingress is defined twice and the copies disagree. I'll read the cited YARP and AppHost code and look for a counterexample.

RR-hosts-07 Revise

Corrected claim: Opportunity. Delete the dead run-mode route `WebSwaggerRoute`. The two ingress builders already share the live web prefixes. Do not publish the yarp project in place of the stock image.

`WebServerApiRoutePrefixes.All` (`goldens/ingress/WebServerApiRoutePrefixes.g.cs:14-27`) is the only list of hosted web `/api` prefixes. Both `yarp/program.cs:90-98` and `ingress-resource.cs:369-372` loop it. `/api` and `/api/health` are `IngressPaths` constants read by both builders (`program.cs:100-113`, `ingress-resource.cs:374-375`). A new hosted web prefix needs no second edit. `IngressRoutePrefixGenerator`'s Design in `ingress-resource.cs:8-13` says that.

`WebAliveRoute` and `GrpcRoute` are JSON literals. `WebAliveRouteIngressPath_` and `GrpcRouteIngressPath_` fail when those literals disagree with the constants the publish routes use. The api catch-all and the web catch-all are the remaining hand-copied paths, and neither has that test.

`WebSwaggerRoute` (`appsettings.Development.json:53-63`) is only in the Development file. Its path `/api/web-server/{**catch-all}` is not in `All`, and nothing else in `source/` or `tests/` names it. OpenAPI and Scalar are `/openapi/v1.json` and `/scalar/v1`, which the web catch-all already carries. In run mode that path goes to web-server. In publish it falls through to the api catch-all. No caller hits it.

The other cited differences are not a second copy of the route table. Publish keeps `AddYarp` (`ingress-resource.cs:116-119`, `program.cs:36-37`). The stock image does not run `UseTrustedProxyForwardedHeaders`. The Design at `ingress-resource.cs:55-56` already says a TLS edge may forward `http`, and names `SiteMetadata:BaseUrl` and `PublicOrigin`. `Mail:PublicBaseUrl` is the mail override. `TrustedProxy` in `appsettings.json` trusts loopback only, and `appsettings.Production.json` has no routes, so publishing this project as it stands neither loads the Development table nor trusts a cluster proxy. RR-hosts-02 is the published grpc destination (cleartext HTTP/1.1). The `/grpc` path and the prefix strip match. That stays with RR-hosts-02.

Fix: delete `WebSwaggerRoute` and the comment that names it. Leave the stock image. Recurrence is the two agreement tests that already exist. Add the same check for the api and web catch-all literals only if those strings should be unable to drift.

ORACLE_RESULT: Done

Status: complete
