using System.Reflection;
using System.Reflection.Emit;
using Xunit;

namespace ProLeak.Python.Tests;

public class FacadeTests
{
    [Theory]
    [InlineData("System.Reflection.Emit, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a")]
    [InlineData("System.Reflection.Emit.ILGeneration, Version=4.0.0.0")]
    [InlineData("System.Reflection.Emit.Lightweight")]
    public void EmitFacadesResolveToTheRuntimeCoreLibrary(string name) =>
        Assert.Same(typeof(AssemblyBuilder).Assembly, PythonHost.ResolveFacade(new AssemblyName(name)));

    [Fact]
    public void OtherAssembliesAreLeftToTheLoader() =>
        Assert.Null(PythonHost.ResolveFacade(new AssemblyName("System.Text.Json")));

    [Fact]
    public void HostAssemblyDoesNotReferenceTheEmitFacade()
    {
        // On Unity's Mono the facade is missing; the resolver must not need it to run.
        var refs = typeof(PythonHost).Assembly.GetReferencedAssemblies();
        Assert.DoesNotContain(refs, r => r.Name != null && r.Name.StartsWith("System.Reflection.Emit"));
    }
}
