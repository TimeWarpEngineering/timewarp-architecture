#region Purpose
// Compile-time unscoped pipeline behaviors for the web-application generated mediator.
#endregion

#region Design
// Generators run in this assembly (not web-server). AddGeneratedMediator is internal to the
// emitting assembly, so web-server calls the public wrapper. FluentValidationBehavior lives in
// Foundation.Contracts; app behaviors start at 500.
#endregion

[assembly: MediatorBehavior(typeof(FluentValidationBehavior<,>), order: 500)]
