#region Purpose
// Assembly-level analyzer suppressions for the timewarp-testing host library.
#endregion

#if(api)
[assembly: SuppressMessage("CodeQuality", "IDE0052:Remove unread private members", Justification = "Constructor assignment starts the nested test server; the field is otherwise unread.", Scope = "member", Target = "~F:TimeWarp.Architecture.Testing.YarpTestServerApplication.ApiTestServerApplication")]
#endif
#if(web)
[assembly: SuppressMessage("CodeQuality", "IDE0052:Remove unread private members", Justification = "Constructor assignment starts the nested test server; the field is otherwise unread.", Scope = "member", Target = "~F:TimeWarp.Architecture.Testing.YarpTestServerApplication.WebTestServerApplication")]
#endif
