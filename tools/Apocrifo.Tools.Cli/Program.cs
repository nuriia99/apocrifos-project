using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.Infrastructure.Impl.Cards;
using Apocrifo.Infrastructure.Impl.Sessions;

using Microsoft.Extensions.DependencyInjection;

var command = args.Length > 0 ? args[0] : "play";
if (!string.Equals(command, "play", StringComparison.Ordinal))
{
    Console.Error.WriteLine("Uso: Apocrifo.Tools.Cli play [ruta-cartas]");
    return 1;
}

try
{
    var cardsPath = args.Length > 1 ? Path.GetFullPath(args[1]) : FindCardsDirectory();
    var services = new ServiceCollection();
    services.AddApplication();
    services.AddSingleton<ICardCatalog>(new JsonCardCatalog(cardsPath));
    services.AddSingleton<ISessionRepository, InMemorySessionRepository>();

    using var provider = services.BuildServiceProvider();
    using var scope = provider.CreateScope();

    var startSession = scope.ServiceProvider.GetRequiredService<StartSessionHandler>();
    var playChoice = scope.ServiceProvider.GetRequiredService<PlayChoiceHandler>();
    var cards = scope.ServiceProvider.GetRequiredService<ICardCatalog>();

    var started = await startSession.HandleAsync(
        StartSessionHandler.DefaultStartCardId,
        CancellationToken.None);
    if (started.IsFailure)
    {
        Console.Error.WriteLine($"No se pudo iniciar la partida: {started.Error!.Message}");
        return 1;
    }

    var sessionToken = started.Value!.SessionToken;
    var state = started.Value.Session.State;

    while (true)
    {
        var cardResult = await cards.GetByIdAsync(state.SceneId, CancellationToken.None);
        if (cardResult.IsFailure)
        {
            Console.Error.WriteLine($"No se encontró la carta '{state.SceneId}': {cardResult.Error!.Message}");
            return 1;
        }

        var card = cardResult.Value!;
        Render(card, state);

        if (card.Type == CardType.Ending)
        {
            Console.WriteLine("Fin de la muestra.");
            return 0;
        }

        Console.Write("Elige una opción (número) o q para salir: ");
        var input = Console.ReadLine();
        if (string.Equals(input, "q", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (!int.TryParse(input, out var index) || index < 1 || index > card.Choices.Count)
        {
            Console.WriteLine("Opción inválida.");
            continue;
        }

        var choice = card.Choices[index - 1];
        var played = await playChoice.HandleAsync(sessionToken, choice.Id, CancellationToken.None);
        if (played.IsFailure)
        {
            Console.WriteLine($"No es posible: {played.Error!.Message}");
            continue;
        }

        state = played.Value!.State;
    }
}
catch (Exception exception) when (exception is DirectoryNotFoundException or InvalidOperationException or IOException)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}

static void Render(Card card, GameState state)
{
    Console.WriteLine();
    Console.WriteLine($"— {card.Title} (acto {card.Act}, turno {state.Turn})");
    Console.WriteLine(card.Body);
    Console.WriteLine();

    for (var index = 0; index < card.Choices.Count; index++)
    {
        var choice = card.Choices[index];
        var requirement = string.IsNullOrWhiteSpace(choice.Requires)
            ? string.Empty
            : $" [requiere {choice.Requires}]";
        Console.WriteLine($"  {index + 1}. {choice.Text}{requirement}");
    }
}

static string FindCardsDirectory()
{
    foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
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

    throw new DirectoryNotFoundException(
        "No se encontró 'content/cards'. Ejecuta desde la raíz del repo o pasa la ruta como argumento.");
}
