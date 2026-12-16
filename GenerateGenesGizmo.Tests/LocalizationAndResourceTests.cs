using System.Xml.Linq;
using Xunit;

namespace GenerateGenesGizmo.Tests {
  public sealed class LocalizationAndResourceTests {
    private static string FindRepoRoot() {
      DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
      while (dir != null) {
        string slnx = Path.Combine(dir.FullName, "GenerateGenesGizmo.slnx");
        if (File.Exists(slnx)) {
          return dir.FullName;
        }
        dir = dir.Parent;
      }

      throw new DirectoryNotFoundException("Repository root not found.");
    }

    [Fact]
    public void EnglishKeyedFile_ContainsAllExpectedKeys() {
      string root = FindRepoRoot();
      string xmlPath = Path.Combine(
        root,
        "Languages",
        "English",
        "Keyed",
        "GenerateGenesGizmo.xml");
      Assert.True(File.Exists(xmlPath));

      XDocument doc = XDocument.Load(xmlPath);
      Dictionary<string, string> entries = doc.Root!
        .Elements()
        .ToDictionary(e => e.Name.LocalName, e => e.Value);

      Assert.Equal("Create genepacks", entries["GGG_CreateGenepacks_Label"]);
      Assert.False(string.IsNullOrWhiteSpace(
        entries["GGG_CreateGenepacks_Desc"]));
      Assert.Equal("Clear Gene Packs", entries["GGG_ClearGenepacks_Label"]);
      Assert.False(string.IsNullOrWhiteSpace(
        entries["GGG_ClearGenepacks_Desc"]));
      Assert.Equal(
        "Are you sure you want to delete all genepacks?",
        entries["GGG_ClearGenepacks_Confirm"]);
      Assert.Equal("Generate", entries["GGG_Button_Generate"]);
      Assert.Equal("Cancel", entries["GGG_Button_Cancel"]);
      Assert.Equal("OK", entries["GGG_Button_OK"]);
      Assert.Equal("Name", entries["GGG_Column_Name"]);
      Assert.Equal("Complexity", entries["GGG_Column_Complexity"]);
      Assert.Equal(
        "Metabolic Efficiency",
        entries["GGG_Column_MetabolicEfficiency"]);
      Assert.False(string.IsNullOrWhiteSpace(
        entries["GGG_Header_SelectAll_Tooltip"]));
      Assert.False(string.IsNullOrWhiteSpace(
        entries["GGG_Status_SelectedCapacity"]));
      Assert.False(string.IsNullOrWhiteSpace(entries["GGG_Search_Tooltip"]));
    }

    [Fact]
    public void JapaneseKeyedFile_MatchesEnglishKeys() {
      string root = FindRepoRoot();
      string enPath = Path.Combine(
        root,
        "Languages",
        "English",
        "Keyed",
        "GenerateGenesGizmo.xml");
      string jaPath = Path.Combine(
        root,
        "Languages",
        "Japanese",
        "Keyed",
        "GenerateGenesGizmo.xml");
      Assert.True(File.Exists(jaPath));

      Dictionary<string, string> enEntries = XDocument.Load(enPath).Root!
        .Elements()
        .ToDictionary(e => e.Name.LocalName, e => e.Value);
      Dictionary<string, string> jaEntries = XDocument.Load(jaPath).Root!
        .Elements()
        .ToDictionary(e => e.Name.LocalName, e => e.Value);

      Assert.Equal(
        enEntries.Keys.OrderBy(k => k),
        jaEntries.Keys.OrderBy(k => k));
      Assert.All(
        jaEntries.Values,
        value => Assert.False(string.IsNullOrWhiteSpace(value)));
    }

    [Fact]
    public void CustomGenerateGenesTexture_ExistsAsValidPng() {
      string root = FindRepoRoot();
      string texPath = Path.Combine(
        root,
        "Textures",
        "GenerateGenesGizmo",
        "GenerateGenes.png");
      Assert.True(File.Exists(texPath));

      byte[] header = new byte[8];
      using FileStream fs = File.OpenRead(texPath);
      int read = fs.Read(header, 0, header.Length);
      Assert.Equal(8, read);
      Assert.Equal(
        new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 },
        header);
    }
  }
}
