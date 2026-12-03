#region Purpose
// Assembly-level analyzer suppressions for the timewarp-testing host library.
#endregion

#region Design
// The api and web targets are fields on YarpTestServerApplication. Template generation strips
// the losing conditional branch, and an assembly suppression whose member is gone is IDE0076,
// so each suppression stays inside its matching conditional.
#endregion

#if(api)
[assembly: SuppressMessage("CodeQuality", "IDE0052:Remove unread private members", Justification = "Constructor assignment starts the nested test server; the field is otherwise unread.", Scope = "member", Target = "~F:TimeWarp.Architecture.Testing.YarpTestServerApplication.ApiTestServerApplication")]
#endif
#if(web)
[assembly: SuppressMessage("CodeQuality", "IDE0052:Remove unread private members", Justification = "Constructor assignment starts the nested test server; the field is otherwise unread.", Scope = "member", Target = "~F:TimeWarp.Architecture.Testing.YarpTestServerApplication.WebTestServerApplication")]
#endif
