# Rich Text Format Document Metadata and Preview for SkyCD

Read document properties and a text excerpt, and generate a preview of the leading content.

## Install and use

In SkyCD 3, open **Options → Plugins → Browse**, search for **Rich Text Format Document Metadata and Preview**, and install the plugin. Restart SkyCD to load it.

## Supported formats

[Rich Text Format (.rtf)](https://www.loc.gov/preservation/digital/formats/fdd/fdd000473.shtml).

## Run the tests

Use the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source.

    dotnet test tests/SkyCD.Plugin.Metadata.Rtf.Tests/SkyCD.Plugin.Metadata.Rtf.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) accompanies the extracted code.
