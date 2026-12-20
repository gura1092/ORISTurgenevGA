using System.Collections.Generic;
using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Models;

namespace YesDarkLordGame.Shared.Data;

public static class GameCardCatalog
{
    private static readonly int[] HintCardIds =
    {
        1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 17, 18, 19, 20, 22,
        23, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41,
        42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59,
        60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 89, 90, 91, 92, 93, 94, 95,
        96, 97, 98, 99, 100, 102, 103, 104, 105, 106, 107, 109, 110, 111, 112,
        113, 114, 115, 117, 118, 119, 120
    };

    private static readonly int[] ActionCardIds =
    {
        16, 21, 24, 71, 72, 74, 75, 76, 77, 78, 79, 80, 81, 82, 83, 101, 108, 116
    };

    private static readonly HashSet<int> RedirectCardIds = new HashSet<int>
    {
        16, 71, 72, 74, 75, 76, 77, 78, 79, 101, 108, 116
    };

    private static readonly HashSet<int> FreezeCardIds = new HashSet<int>
    {
        16, 21, 24, 71, 72, 75, 77, 80, 81, 82, 83, 116
    };

    private static readonly HashSet<int> NoSkullCardIds = new HashSet<int> { 21, 81, 82 };

    public static string GetImageFileName(int cardId) => $"card_{cardId:000}.jpg";

    public static List<GameCard> CreateCards()
    {
        var cards = new List<GameCard>();

        foreach (var id in HintCardIds)
        {
            cards.Add(new GameCard
            {
                Id = id,
                Name = $"Намёк №{id:000}",
                Type = CardType.Hint,
                Description = "Карта намёка: свяжите с ней своё оправдание.",
                ImagePath = GetImageFileName(id)
            });
        }

        foreach (var id in ActionCardIds)
        {
            var canRedirect = RedirectCardIds.Contains(id);
            var canFreeze = FreezeCardIds.Contains(id);
            var hasSkull = !NoSkullCardIds.Contains(id);

            cards.Add(new GameCard
            {
                Id = id,
                Name = canRedirect && canFreeze
                    ? "Перевод стрелок / Замри!"
                    : canRedirect ? "Перевод стрелок" : "Замри!",
                Type = CardType.Action,
                Description = (hasSkull ? "С черепом" : "Без черепов (карта пощады)"),
                ImagePath = GetImageFileName(id),
                CanRedirect = canRedirect,
                CanFreeze = canFreeze,
                HasSkull = hasSkull
            });
        }

        return cards;
    }
}
