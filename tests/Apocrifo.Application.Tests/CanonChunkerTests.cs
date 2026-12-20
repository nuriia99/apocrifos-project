using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class CanonChunkerTests
{
    [Fact]
    public void Chunk_splits_markdown_sections_and_builds_stable_citations()
    {
        var document = new CanonDocument("vespera", """
            # Véspera

            Véspera es una ciudad construida sobre un texto.

            ## Los tachones

            Un tachón no es una mancha. Es una corrección.

            La tinta brilla unos minutos.
            """);

        var chunks = CanonChunker.Chunk(document);

        chunks.Should().HaveCount(2);

        chunks[0].Id.Should().Be("vespera#vespera");
        chunks[0].Source.Should().Be("vespera");
        chunks[0].Heading.Should().Be("Véspera");
        chunks[0].Content.Should().Be("Véspera es una ciudad construida sobre un texto.");
        chunks[0].Citation.Should().Be("canon:vespera#vespera");

        chunks[1].Id.Should().Be("vespera#los-tachones");
        chunks[1].Source.Should().Be("vespera");
        chunks[1].Heading.Should().Be("Los tachones");
        chunks[1].Content.Should().Be(
            "Un tachón no es una mancha. Es una corrección.\n\nLa tinta brilla unos minutos.");
        chunks[1].Citation.Should().Be("canon:vespera#los-tachones");
    }

    [Fact]
    public void Chunk_splits_long_sections_and_suffixes_citations()
    {
        var first = new string('a', 500);
        var second = new string('b', 500);
        var document = new CanonDocument(
            "doc",
            $"# Título\n\n## Sección\n\n{first}.\n\n{second}.\n");

        var chunks = CanonChunker.Chunk(document);

        chunks.Should().HaveCount(2);
        chunks.Select(chunk => chunk.Id).Should().Equal("doc#seccion", "doc#seccion-2");
        chunks.Should().OnlyContain(chunk => chunk.Content.Length <= CanonChunker.MaxChunkChars);
        chunks[0].Content.Should().Be($"{first}.");
        chunks[1].Content.Should().Be($"{second}.");
    }

    [Fact]
    public void Chunk_splits_long_paragraphs_by_sentence_and_hard_split()
    {
        var sentence = "Una frase suficientemente larga para ocupar espacio en el fragmento";
        var paragraph = string.Join(
            ' ',
            Enumerable.Repeat(sentence, 12).Select(text => $"{text}."));
        var longWord = new string('x', CanonChunker.MaxChunkChars + 100);
        var document = new CanonDocument(
            "doc",
            $"# Título\n\n## Sección\n\n{paragraph}\n\n{longWord}\n");

        var chunks = CanonChunker.Chunk(document);

        chunks.Should().HaveCountGreaterThan(1);
        chunks.Should().OnlyContain(chunk => chunk.Content.Length <= CanonChunker.MaxChunkChars);
        chunks.Select(chunk => chunk.Id).Should().OnlyHaveUniqueItems();
        chunks.Should().OnlyContain(chunk => chunk.Id.StartsWith("doc#seccion", StringComparison.Ordinal));
    }

    [Fact]
    public void Chunk_deduplicates_duplicate_headings()
    {
        var document = new CanonDocument(
            "doc",
            "# Doc\n\n## Nota\n\nPrimera.\n\n## Nota\n\nSegunda.\n");

        var chunks = CanonChunker.Chunk(document);

        chunks.Select(chunk => chunk.Id).Should().Equal("doc#nota", "doc#nota-2");
        chunks.Select(chunk => chunk.Heading).Should().Equal("Nota", "Nota");
    }

    [Fact]
    public void Chunk_skips_empty_sections_and_ignores_non_heading_hashes()
    {
        var document = new CanonDocument(
            "doc",
            "# Doc\n\n## Vacía\n\n## ¿Qué es el Canon?\n\nC# no es un encabezado.\n");

        var chunks = CanonChunker.Chunk(document);

        chunks.Should().ContainSingle();
        chunks[0].Id.Should().Be("doc#que-es-el-canon");
        chunks[0].Heading.Should().Be("¿Qué es el Canon?");
        chunks[0].Content.Should().Be("C# no es un encabezado.");
    }

    [Fact]
    public void Chunk_returns_empty_for_empty_markdown()
    {
        var chunks = CanonChunker.Chunk(new CanonDocument("doc", "   "));

        chunks.Should().BeEmpty();
    }

    [Fact]
    public void Chunk_requires_a_source()
    {
        var action = () => CanonChunker.Chunk(new CanonDocument(" ", "# Doc\n\nTexto."));

        action.Should().Throw<ArgumentException>();
    }
}
