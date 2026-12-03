# OASim — Third-Party Notices and Acknowledgements

OASim's project-level public-domain dedication is provided in the root
[LICENSE](LICENSE) file. Third-party material retains its applicable terms;
the project's CC0 dedication does not replace those terms. This file records
third-party attributions and, in a separate informational section, direct
package dependency declarations.

## Included font assets

### Open Sans 1.10

Open Sans font files are included in:

- `SRTRMatchRunApplication/OASim/Assets/Fonts/Open_Sans/`
- `SRTRMatchRunApplication/MRCalc/Assets/Fonts/Open_Sans/`

The included styles are Regular, Italic, Light, Light Italic, SemiBold,
SemiBold Italic, Bold, Bold Italic, ExtraBold, and ExtraBold Italic. The
corresponding files in the two directories are identical.

The font files identify their license as the Apache License, Version 2.0,
and contain the following copyright and trademark statements across the set:

> Digitized data copyright © 2010-2011, Google Corporation.
>
> Digitized data copyright © 2011, Google Corporation.
>
> Open Sans is a trademark of Google and may be registered in certain jurisdictions.

The font metadata identifies Ascender Corporation as the manufacturer.
The Apache License text for Open Sans is included in the Open Sans section of
[OASim's existing credits](SRTRMatchRunApplication/OASim/Assets/credits.html)
and [MRCalc's existing credits](SRTRMatchRunApplication/MRCalc/Assets/credits.html).

## Source and documentation acknowledgements

### Windows Installer script

`SRTRMatchRunApplication/OASimSetup/WiRunSQL.vbs` identifies itself as a
Windows Installer utility and retains this notice:

> Copyright (c) Microsoft Corporation. All rights reserved.

The original notice remains in the script. This acknowledgement does not
replace or grant permission under the script's applicable distribution terms.

### Expression visitor

The source comment preceding `ParameterExtractionVisitor` in
`SRTRMatchRunApplication/MatchRunEngine/Expressions/MRExpression.cs`
identifies the class as adapted from:

- [State of the Art Expression Evaluation — CodeProject](https://www.codeproject.com/Articles/18880/State-of-the-Art-Expression-Evaluation)

The source attribution is retained in that file. This acknowledgement does
not assign a license to the adapted material.

### Referenced programming discussions

The following references are retained in the source. They identify the
discussions cited by the code comments; listing a reference here does not
assert that all content from the linked page was incorporated.

- `MatchRunEngine/Fields/FieldTypes/HLACheckField.cs` identifies its
  whitespace-trimming LINQ syntax as based on
  [Stack Overflow answer 12111647](https://stackoverflow.com/a/12111647).
- `MatchRunEngine/Expressions/MRExpression.cs` cites
  [a GetHashCode algorithm discussion](https://stackoverflow.com/questions/263400/what-is-the-best-algorithm-for-overriding-gethashcode)
  in its hash-calculation comments.
- `SimulationEngine/AllocationSystem.cs` cites
  [Stack Overflow answer 6146742](https://stackoverflow.com/a/6146742)
  concerning preservation of ordering by `Where()`.

These paths are relative to `SRTRMatchRunApplication/`.

### Code of conduct

[CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) identifies its text as adapted from
[Contributor Covenant, version 1.0.0](https://www.contributor-covenant.org/version/1/0/0/).
It also acknowledges the United States Digital Service's
[Justice40 repository](https://github.com/usds/justice40-tool), from which
the document was forked. Those acknowledgements remain in the original file.

## Direct package dependency acknowledgements — informational

The following package/version pairs are declared across the repository's
ten C# project files. This section is an informational declaration inventory,
not a statement that package source or binaries are bundled in this source
repository. It does not establish resolved versions, transitive dependency
coverage, or installation. Package links identify the corresponding NuGet
version pages; those links do not replace license material required for any
distribution that includes the packages.

| Package | Declared version |
| --- | --- |
| [Avalonia](https://www.nuget.org/packages/Avalonia/0.10.19) | 0.10.19 |
| [Avalonia.Desktop](https://www.nuget.org/packages/Avalonia.Desktop/0.10.19) | 0.10.19 |
| [BenchmarkDotNet](https://www.nuget.org/packages/BenchmarkDotNet/0.14.0) | 0.14.0 |
| [BenchmarkDotNet.Diagnostics.Windows](https://www.nuget.org/packages/BenchmarkDotNet.Diagnostics.Windows/0.14.0) | 0.14.0 |
| [CommandLineParser](https://www.nuget.org/packages/CommandLineParser/2.9.1) | 2.9.1 |
| [CoreCLR-NCalc](https://www.nuget.org/packages/CoreCLR-NCalc/3.1.253) | 3.1.253 |
| [FluentAssertions](https://www.nuget.org/packages/FluentAssertions/7.2.2) | 7.2.2 |
| [JunitXml.TestLogger](https://www.nuget.org/packages/JunitXml.TestLogger/5.0.0) | 5.0.0 |
| [MathNet.Numerics](https://www.nuget.org/packages/MathNet.Numerics/5.0.0) | 5.0.0 |
| [Microsoft.Extensions.Configuration](https://www.nuget.org/packages/Microsoft.Extensions.Configuration/10.0.14) | 10.0.14 |
| [Microsoft.Extensions.Configuration.Json](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Json/10.0.14) | 10.0.14 |
| [Microsoft.NET.Test.Sdk](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/17.12.0) | 17.12.0 |
| [Microsoft.Win32.Registry](https://www.nuget.org/packages/Microsoft.Win32.Registry/5.0.0) | 5.0.0 |
| [Serilog](https://www.nuget.org/packages/Serilog/4.2.0) | 4.2.0 |
| [Serilog.Expressions](https://www.nuget.org/packages/Serilog.Expressions/5.0.0) | 5.0.0 |
| [Serilog.Settings.Configuration](https://www.nuget.org/packages/Serilog.Settings.Configuration/9.0.0) | 9.0.0 |
| [Serilog.Sinks.Console](https://www.nuget.org/packages/Serilog.Sinks.Console/6.0.0) | 6.0.0 |
| [Serilog.Sinks.File](https://www.nuget.org/packages/Serilog.Sinks.File/6.0.0) | 6.0.0 |
| [ShellProgressBar](https://www.nuget.org/packages/ShellProgressBar/5.2.0) | 5.2.0 |
| [System.Configuration.ConfigurationManager](https://www.nuget.org/packages/System.Configuration.ConfigurationManager/10.0.14) | 10.0.14 |
| [System.Data.Odbc](https://www.nuget.org/packages/System.Data.Odbc/10.0.14) | 10.0.14 |
| [xunit](https://www.nuget.org/packages/xunit/2.9.3) | 2.9.3 |
| [xunit.runner.visualstudio](https://www.nuget.org/packages/xunit.runner.visualstudio/3.0.1) | 3.0.1 |
| [YamlDotNet](https://www.nuget.org/packages/YamlDotNet/16.3.0) | 16.3.0 |

The existing credits pages retain additional historical component
acknowledgements. Their inclusion there does not establish that every listed
component is included in this source distribution.