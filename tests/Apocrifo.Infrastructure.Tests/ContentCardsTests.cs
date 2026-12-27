using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Cards;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class ContentCardsTests
{
    private static readonly string CardsDirectory = FindContentDirectory();
    private static readonly JsonCardCatalog Catalog = new(CardsDirectory);

    [Fact]
    public async Task Content_has_the_twenty_eight_cards_and_three_endings()
    {
        var cards = await LoadAllAsync();

        cards.Should().HaveCount(28);
        cards
            .GroupBy(card => card.Act)
            .ToDictionary(group => group.Key, group => group.Count())
            .Should()
            .BeEquivalentTo(new Dictionary<int, int>
            {
                [1] = 9,
                [2] = 11,
                [3] = 8
            });
        cards.Count(card => card.Type == CardType.Ending).Should().Be(3);
    }

    [Fact]
    public async Task All_scene_changes_target_existing_cards()
    {
        var cards = await LoadAllAsync();

        foreach (var card in cards)
        {
            foreach (var choice in card.Choices)
            {
                foreach (var change in card.EffectiveEffects.Concat(choice.EffectiveEffects))
                {
                    if (change.Path != "scene")
                    {
                        continue;
                    }

                    var target = change.Value.GetString();
                    target.Should().NotBeNullOrWhiteSpace(
                        $"{card.Id}/{choice.Id} must target an existing card");

                    var result = await Catalog.GetByIdAsync(
                        target!,
                        TestContext.Current.CancellationToken);
                    result.IsSuccess.Should().BeTrue(
                        $"{card.Id}/{choice.Id} targets missing card {target}");
                }
            }
        }
    }

    [Fact]
    public async Task Every_card_is_reachable_from_the_start()
    {
        var cards = (await LoadAllAsync()).ToDictionary(card => card.Id);
        var visited = CollectReachable(cards, "acto1-01");

        visited.Should().BeEquivalentTo(cards.Keys);
        cards.Values.Count(card => card.Type == CardType.Ending).Should().Be(3);
    }

    [Fact]
    public async Task Each_act_two_route_leads_to_its_own_ending()
    {
        var cards = (await LoadAllAsync()).ToDictionary(card => card.Id);

        CollectReachable(cards, "acto2-02").Should().BeEquivalentTo(
        [
            "acto2-02", "acto2-09", "acto2-05", "acto2-08",
            "acto3-01", "acto3-06", "acto3-03"
        ]);
        CollectReachable(cards, "acto2-03").Should().BeEquivalentTo(
        [
            "acto2-03", "acto2-10", "acto2-07",
            "acto3-02", "acto3-07", "acto3-05"
        ]);
        CollectReachable(cards, "acto2-04").Should().BeEquivalentTo(
        [
            "acto2-04", "acto2-11", "acto2-06",
            "acto3-08", "acto3-04"
        ]);
    }

    [Fact]
    public async Task Story_explains_the_prefect_the_list_and_the_witness()
    {
        StoryText.Prologue.Should()
            .Contain("El Prefecto")
            .And.Contain("lista de escribas desaparecidos");

        var prefect = await Catalog.GetByIdAsync(
            "acto2-02",
            TestContext.Current.CancellationToken);
        prefect.IsSuccess.Should().BeTrue();
        prefect.Value!.Body.Should()
            .Contain("guardián del orden escrito")
            .And.Contain("lista de escribas desaparecidos");

        var witness = await Catalog.GetByIdAsync(
            "acto2-05",
            TestContext.Current.CancellationToken);
        witness.IsSuccess.Should().BeTrue();
        witness.Value!.Body.Should()
            .Contain("testigo de la primera corrección")
            .And.Contain("lista del Prefecto");
    }

    [Fact]
    public async Task Opening_cards_introduce_the_player_role_and_the_investigation()
    {
        var first = await Catalog.GetByIdAsync(
            "acto1-01",
            TestContext.Current.CancellationToken);
        var second = await Catalog.GetByIdAsync(
            "acto1-02",
            TestContext.Current.CancellationToken);

        first.IsSuccess.Should().BeTrue();
        first.Value!.Body.Should()
            .Contain("Eres el último escriba de Véspera")
            .And.Contain("lo que se escribe en el Canon se vuelve verdad")
            .And.Contain("custodiar el Canon en el Archivo Mayor")
            .And.Contain("«no lo recuerdes»");

        second.IsSuccess.Should().BeTrue();
        second.Value!.Body.Should()
            .Contain("Tu oficio te obliga a investigar")
            .And.Contain("La pista del tachón te lleva al Archivo Menor")
            .And.Contain("La puerta del Archivo Menor está cerrada con llave")
            .And.Contain("Sobre la cerradura hay un sello de lacre rojo del Prefecto")
            .And.NotContain("tira de pergamino")
            .And.Contain("alguien ha estado aquí hace poco");
    }

    [Fact]
    public async Task Closing_the_canon_without_writing_does_not_attribute_a_new_line_to_the_player()
    {
        var result = await Catalog.GetByIdAsync(
            "acto1-05",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Body.Should()
            .Contain("queda la marca de lo que hiciste")
            .And.Contain("No recuerdas haberlo hecho")
            .And.NotContain("línea nueva");
    }

    [Fact]
    public async Task Every_choice_has_a_context()
    {
        var cards = await LoadAllAsync();

        foreach (var card in cards)
        {
            foreach (var choice in card.Choices)
            {
                choice.Context.Should().NotBeNullOrWhiteSpace(
                    $"{card.Id}/{choice.Id} needs context");
                choice.Context!.Length.Should().BeLessThanOrEqualTo(140);
            }
        }
    }

    [Fact]
    public async Task Acto_one_branches_grant_the_key_needed_by_the_prefect()
    {
        var cards = (await LoadAllAsync()).ToDictionary(card => card.Id);

        foreach (var cardId in new[] { "acto1-06", "acto1-07" })
        {
            cards[cardId].EffectiveEffects.Should().Contain(change =>
                change.Op == StateChange.Add
                && change.Path == "inventory.llave_prefecto");
        }
    }

    [Fact]
    public async Task Required_choices_explain_their_requirement_in_context()
    {
        var cards = await LoadAllAsync();

        foreach (var card in cards)
        {
            foreach (var choice in card.Choices.Where(choice => choice.Requires is not null))
            {
                choice.Context.Should().ContainAny(
                    ["Solo está disponible", "solo si", "Solo si"],
                    $"{card.Id}/{choice.Id} should explain its requirement");
            }
        }
    }

    [Fact]
    public async Task Every_choice_applies_at_most_five_changes()
    {
        var cards = await LoadAllAsync();

        foreach (var card in cards)
        {
            foreach (var choice in card.Choices)
            {
                (card.EffectiveEffects.Count + choice.EffectiveEffects.Count)
                    .Should()
                    .BeLessThanOrEqualTo(5, $"{card.Id}/{choice.Id}");
            }
        }
    }

    [Fact]
    public void Canon_files_exist()
    {
        var canonDirectory = Path.Combine(
            Path.GetDirectoryName(CardsDirectory)!,
            "canon");

        Directory.Exists(canonDirectory).Should().BeTrue();
        Directory.EnumerateFiles(canonDirectory, "*.md").Should().NotBeEmpty();
    }

    private static HashSet<string> CollectReachable(
        IReadOnlyDictionary<string, Card> cards,
        string start)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal) { start };
        var queue = new Queue<string>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var current = cards[queue.Dequeue()];
            foreach (var choice in current.Choices)
            {
                foreach (var change in current.EffectiveEffects.Concat(choice.EffectiveEffects))
                {
                    if (change.Path != "scene")
                    {
                        continue;
                    }

                    var target = change.Value.GetString();
                    if (target is not null && visited.Add(target))
                    {
                        queue.Enqueue(target);
                    }
                }
            }
        }

        return visited;
    }

    private static async Task<List<Card>> LoadAllAsync()
    {
        var cards = new List<Card>();

        foreach (var file in Directory
            .EnumerateFiles(CardsDirectory, "*.json")
            .OrderBy(file => file, StringComparer.Ordinal))
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var result = await Catalog.GetByIdAsync(
                id,
                TestContext.Current.CancellationToken);

            result.IsSuccess.Should().BeTrue($"card file {file} must load");
            cards.Add(result.Value!);
        }

        return cards;
    }

    private static string FindContentDirectory()
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                var candidate = Path.Combine(directory.FullName, "content", "cards");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                directory = directory.Parent;
            }
        }

        throw new DirectoryNotFoundException("content/cards was not found.");
    }
}
