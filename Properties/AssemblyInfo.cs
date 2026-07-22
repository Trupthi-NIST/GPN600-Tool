using System.Reflection;
using System.Resources;

// Forced manually because Microsoft.NET.Sdk auto-generation of these two attributes
// was not propagating to the Win32 VERSIONINFO resource on this build. Keeping them
// here guarantees Windows Explorer Properties → Details shows the expected values.
//   - InformationalVersion → "Product version" field
//   - NeutralResourcesLanguage → "Language" field (LANGID 0x0409 = English-US)
[assembly: AssemblyInformationalVersion("1.1.1")]
[assembly: NeutralResourcesLanguage("en-US")]
