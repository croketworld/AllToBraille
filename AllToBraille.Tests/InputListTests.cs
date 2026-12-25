using AllToBraille.Core.Documents;

namespace AllToBraille.Tests;

public sealed class InputListTests : TestFolder
{
    [Fact]
    public void AFolderOnlyGivesDocuments()
    {
        string[] documents = [Write("a.txt"), Write("sub/b.DOCX")];
        Write("a.brf");
        Write("a.unicode.txt");
        Write("foto.png");

        Assert.Equal(documents, InputList.Expand([Folder]));
        Assert.Equal(documents[..1], InputList.Expand([Folder, At("a.txt")], recursive: false));
    }

    [Theory]
    [InlineData("list.txt", "a.txt\n\n\"b.txt\"\nno.txt")]
    [InlineData("x.json", """{ "files": ["a.txt", "b.txt"], "paths": ["no.txt"] }""")]
    [InlineData("x.json", """["a.txt", "b.txt", "no.txt"]""")]
    public void AListIsRelativeToItsFolder(string name, string content)
    {
        Write("a.txt");
        Write("b.txt");
        string[] expected = [At("a.txt"), At("b.txt"), At("no.txt")];
        Assert.Equal(expected, InputList.Expand([Write(name, content)]));
        Assert.Equal(expected, InputList.Read(At(name)));
    }

    [Theory]
    [InlineData("listado.txt", "Pan\nLeche")]
    [InlineData("datos.json", """{ "nombre": "Ana" }""")]
    [InlineData("datos.json", """["Pan", "Leche"]""")]
    [InlineData("datos.json", """{ "files": 3 }""")]
    [InlineData("datos.json", "{ roto")]
    public void ADocumentIsNotTakenForAList(string name, string content)
    {
        var path = Write(name, content);
        Assert.Equal([path], InputList.Expand([path]));
    }

    [Theory]
    [InlineData("a.json", "{}")]
    [InlineData("a.json", "{ roto")]
    [InlineData("a.txt", "\n")]
    public void AnEmptyOrDamagedListIsAnError(string name, string content) =>
        Assert.Throws<InvalidDataException>(() => InputList.Read(Write(name, content)));

    [Fact]
    public void AMissingPathIsKeptToShowItsError() => Assert.Equal([At("no.txt")], InputList.Expand([At("no.txt")]));
}