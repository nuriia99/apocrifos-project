using Apocrifo.Domain;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Domain.Tests;

public sealed class StoryTextTests
{
    [Fact]
    public void Prologue_explains_the_world_the_role_and_the_goal()
    {
        StoryText.PrologueParagraphs.Should().HaveCount(4);
        StoryText.Prologue.Should().Contain("Véspera es una ciudad construida sobre un texto");
        StoryText.Prologue.Should().Contain("Eres su último escriba");
        StoryText.Prologue.Should().Contain("custodiar el Canon en el Archivo Mayor");
        StoryText.Prologue.Should().Contain("Tu objetivo: averiguar quién está borrando el Canon");
        StoryText.Prologue.Should().Be(string.Join("\n\n", StoryText.PrologueParagraphs));
    }

    [Fact]
    public void Role_reminder_summarises_the_player_role()
    {
        StoryText.RoleReminder.Should().Contain("el último escriba de Véspera");
        StoryText.RoleReminder.Should().Contain("Custodias el Canon");
        StoryText.RoleReminder.Should().Contain("recuerdas el mundo anterior a los tachones");
    }
}
