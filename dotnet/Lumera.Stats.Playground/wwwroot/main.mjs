import { dotnet } from './_framework/dotnet.js';
const runtime = await dotnet.create();
const assembly = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
export const api = assembly.Lumera.Stats.Playground.StatGraph;
