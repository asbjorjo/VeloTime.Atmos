using Microsoft.Extensions.Hosting;
using VeloTime.Agent;
using VeloTime.Agent.Atmos;

var builder = Host.CreateApplicationBuilder(args);

// Configure core agent services
builder.ConfigureAgent(AtmosOptions.AgentType);

builder.AddAtmos();

await builder.RunAgent();
