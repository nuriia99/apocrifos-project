namespace Apocrifo.Domain;

public static class StoryText
{
    public static readonly IReadOnlyList<string> PrologueParagraphs =
    [
        "Véspera es una ciudad construida sobre un texto: lo que se escribe en el Canon se vuelve verdad.",
        "Eres su último escriba. Recuerdas el mundo anterior a los tachones, aunque cada corrección te arranca un recuerdo. Llevas tinta en los dedos y una letra que reconoces incluso cuando no recuerdas haberla escrito. Tu oficio es custodiar el Canon en el Archivo Mayor y corregir lo que se tuerce. El Prefecto, guardián del orden escrito, decide qué correcciones son legales y guarda una lista de escribas desaparecidos.",
        "Esta noche despiertas con el Canon abierto. Alguien ha tachado una línea mientras dormías. Un tachón no es una mancha: borra una parte del mundo y reescribe lo que dependía de ella. En el margen, tu propia letra dice: «no lo recuerdes».",
        "Tu objetivo: averiguar quién está borrando el Canon y qué oculta la lista de escribas desaparecidos antes de que te borre a ti. Lee cada carta, elige una opción o escribe lo que intentas; el mundo responderá."
    ];

    public static string Prologue => string.Join("\n\n", PrologueParagraphs);

    public const string RoleReminder =
        "el último escriba de Véspera. Custodias el Canon y recuerdas el mundo anterior a los tachones.";
}
