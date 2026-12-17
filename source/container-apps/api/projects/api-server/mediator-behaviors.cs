#region Purpose
// Compile-time unscoped pipeline behaviors for the api-server generated mediator.
#endregion

#region Design
// MeteringPipelineBehavior (task 309, the metering seam) wraps FluentValidationBehavior, so a
// metered call that fails validation is recorded as not succeeded. App behaviors start at 500.
#endregion

[assembly: MediatorBehavior(typeof(MeteringPipelineBehavior<,>), order: 500)]
[assembly: MediatorBehavior(typeof(FluentValidationBehavior<,>), order: 510)]
