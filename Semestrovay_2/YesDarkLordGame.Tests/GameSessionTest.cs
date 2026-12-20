using Microsoft.VisualStudio.TestTools.UnitTesting;
using YesDarkLordGame.Shared.Data;
using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Game;
using YesDarkLordGame.Shared.Models;

namespace YesDarkLordGame.Tests.Game;

[TestClass]
public class GameSessionTests
{
    private const int Redirect1 = 101, Redirect2 = 102, Freeze1 = 104, Freeze2 = 105, Both = 106;

    private static List<Player> CreateTestPlayers(int count = 4)
    {
        return Enumerable.Range(1, count).Select(i => new Player { Name = $"Игрок {i}" }).ToList();
    }

    private static List<GameCard> CreateTestCards(bool skulls = true)
    {
        var cards = new List<GameCard>();

        for (var i = 1; i <= 30; i++)
            cards.Add(new GameCard { Id = i, Name = $"Подсказка {i}", Type = CardType.Hint });

        for (var i = 101; i <= 118; i++)
        {
            cards.Add(new GameCard
            {
                Id = i,
                Name = $"Действие {i}",
                Type = CardType.Action,
                CanRedirect = i is >= 101 and <= 103 or Both or >= 107,
                CanFreeze = i is 104 or 105 or Both,
                HasSkull = skulls
            });
        }

        return cards;
    }

    private static (GameSession Session, List<Player> Players, Player Overlord, List<Player> Servants) Start(
        int count = 4, bool skulls = true)
    {
        var players = CreateTestPlayers(count);
        var session = new GameSession(players, CreateTestCards(skulls), new Random(1));
        session.StartGame(players[0].Id);
        return (session, players, players[0], players.Skip(1).ToList());
    }

    private static void SetHand(Player p, int[] hints, int[] actions)
    {
        p.HintCards.Clear();
        p.HintCards.AddRange(hints);
        p.ActionCards.Clear();
        p.ActionCards.AddRange(actions);
    }

    private static void GiveGlares(GameSession s, Player overlord, Player servant, int times)
    {
        for (var i = 0; i < times; i++)
        {
            var other = s.Players.First(p => p.Role == PlayerRole.Servant && p.Id != servant.Id);

            if (s.LastGlaredPlayerId == servant.Id)
                s.AskServant(overlord.Id, other.Id);
            else
                s.AskServant(overlord.Id, servant.Id);

            s.GiveGlare(overlord.Id, servant.Id);
        }
    }

    [TestMethod]
    public void StartGame_ShouldAssignRolesToPlayers()
    {
        var (session, players, overlord, servants) = Start();

        Assert.AreEqual(GameStatus.InProgress, session.Status);
        Assert.AreEqual(GamePhase.WaitingForOverlord, session.Phase);
        Assert.AreEqual(PlayerRole.Overlord, overlord.Role);
        Assert.AreEqual(overlord.Id, session.OverlordId);
        Assert.IsNull(session.ActivePlayerId);
        Assert.AreEqual(0, overlord.HintCards.Count);

        foreach (var s in servants)
        {
            Assert.AreEqual(PlayerRole.Servant, s.Role);
            Assert.AreEqual(3, s.HintCards.Count);
            Assert.AreEqual(3, s.ActionCards.Count);
        }
    }

    [TestMethod]
    public void Constructor_ShouldRequireThreeToSixPlayers()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new GameSession(CreateTestPlayers(2), CreateTestCards()));
        Assert.ThrowsExactly<ArgumentException>(() => new GameSession(CreateTestPlayers(7), CreateTestCards()));
        Start(3);
        Start(6);
    }

    [TestMethod]
    public void AskServant_ShouldStartSelectedServantTurn()
    {
        var (session, players, overlord, servants) = Start();
        session.AskServant(overlord.Id, servants[1].Id);

        Assert.AreEqual(GamePhase.ServantTurn, session.Phase);
        Assert.AreEqual(servants[1].Id, session.ActivePlayerId);
        Assert.AreEqual(3, servants[1].ActionCards.Count);
    }

    [TestMethod]
    public void AskServant_EmptyQuestion_UsesDefault_AndOnlyOverlordCanAsk()
    {
        var (session, players, overlord, servants) = Start();

        Assert.ThrowsExactly<InvalidOperationException>(() => session.AskServant(servants[0].Id, servants[1].Id, ""));
        session.AskServant(overlord.Id, servants[0].Id, "");
        Assert.AreEqual(servants[0].Id, session.ActivePlayerId);
    }

    [TestMethod]
    public void PlayHint_AllowsOnlyTwoStandaloneHints()
    {
        var (session, _, overlord, servants) = Start();
        var s = servants[0];
        SetHand(s, new[] { 1, 2, 3 }, new[] { Redirect1, Freeze1, Freeze2 });
        session.AskServant(overlord.Id, s.Id);

        session.PlayHint(s.Id, 1, "раз");
        session.PlayHint(s.Id, 2, "два");

        Assert.AreEqual(2, session.CurrentTurnHintCount);
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayHint(s.Id, 3, "три"));
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayHint(servants[1].Id, 3, "не мой ход"));
    }

    [TestMethod]
    public void PlayRedirect_WithSingleHint_PassesTurn()
    {
        var (session, _, overlord, servants) = Start();
        var a = servants[0];
        var b = servants[1];
        SetHand(a, new[] { 1, 2, 3 }, new[] { Redirect1, Freeze1, Freeze2 });
        SetHand(b, new[] { 4, 5, 6 }, new[] { Freeze1, Freeze2, Redirect2 });
        session.AskServant(overlord.Id, a.Id);

        session.PlayRedirect(a.Id, Redirect1, 1, b.Id, "Это всё он!");

        Assert.AreEqual(b.Id, session.ActivePlayerId);
        Assert.AreEqual(3, a.HintCards.Count);
        Assert.IsFalse(a.ActionCards.Contains(Redirect1));
        Assert.AreEqual(4, b.ActionCards.Count);
        Assert.AreEqual(0, session.CurrentTurnHintCount);
        Assert.AreEqual(GamePhase.ServantTurn, session.Phase);
    }

    [TestMethod]
    public void PlayRedirect_AfterTwoHints_IsAllowed_ThirdHintCountsWithRedirect()
    {
        var (session, _, overlord, servants) = Start();
        var a = servants[0];
        SetHand(a, new[] { 1, 2, 3 }, new[] { Redirect1, Freeze1, Freeze2 });
        session.AskServant(overlord.Id, a.Id);
        session.PlayHint(a.Id, 1, "раз");
        session.PlayHint(a.Id, 2, "два");

        session.PlayRedirect(a.Id, Redirect1, 3, servants[2].Id, "три и перевод");

        Assert.AreEqual(servants[2].Id, session.ActivePlayerId);
    }

    [TestMethod]
    public void PlayRedirect_InvalidCases_Throw()
    {
        var (session, _, overlord, servants) = Start();
        var a = servants[0];
        SetHand(a, new[] { 1, 2, 3 }, new[] { Redirect1, Freeze1, Freeze2 });
        session.AskServant(overlord.Id, a.Id);

        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayRedirect(a.Id, Redirect1, 1, a.Id, "я"));
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayRedirect(a.Id, Freeze1, 1, servants[1].Id, "нет"));
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayRedirect(a.Id, Redirect1, 1, overlord.Id, "властелин"));
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayRedirect(a.Id, Redirect1, 1, servants[1].Id, " "));
        Assert.AreEqual(3, a.HintCards.Count);
    }

    [TestMethod]
    public void Freeze_OffTurnPlayer_ForcesStorytellerToRespond()
    {
        var (session, _, overlord, servants) = Start();
        var a = servants[0];
        var f = servants[1];
        SetHand(a, new[] { 1, 2, 3 }, new[] { Redirect1, Freeze1, Freeze2 });
        SetHand(f, new[] { 4, 5, 6 }, new[] { Freeze1, Freeze2, Redirect2 });
        session.AskServant(overlord.Id, a.Id);

        session.PlayFreeze(f.Id, Freeze1, 4, "Не слушайте его!");

        Assert.IsTrue(session.MustRespondToFreeze);
        Assert.AreEqual(4, session.ActiveFreezeHintCardId);
        Assert.AreEqual(2, f.HintCards.Count);
        Assert.AreEqual(2, f.ActionCards.Count);
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayHint(a.Id, 1, "игнорирую"));
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayFreeze(servants[2].Id, Freeze1, 7, "второй"));

        session.RespondToFreeze(a.Id, "Ну... там ещё был гном");

        Assert.IsFalse(session.MustRespondToFreeze);
        session.PlayHint(a.Id, 1, "продолжаю");
    }

    [TestMethod]
    public void Freeze_Restrictions()
    {
        var (session, _, overlord, servants) = Start();
        var a = servants[0];
        SetHand(a, new[] { 1, 2, 3 }, new[] { Freeze1, Freeze2, Redirect1 });
        SetHand(servants[1], new[] { 4, 5, 6 }, new[] { Redirect1, Redirect2, Redirect1 + 100 });

        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayFreeze(a.Id, Freeze1, 1, "рано"));

        session.AskServant(overlord.Id, a.Id);
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayFreeze(a.Id, Freeze1, 1, "в свой ход"));
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayFreeze(overlord.Id, Freeze1, 1, "властелин"));
        Assert.ThrowsExactly<InvalidOperationException>(() => session.PlayFreeze(servants[1].Id, Redirect1, 4, "нет значка"));
    }

    [TestMethod]
    public void AcceptGlare_OnlyWithoutRedirectOrHints()
    {
        var (session, _, overlord, servants) = Start();
        var a = servants[0];
        SetHand(a, new[] { 1, 2, 3 }, new[] { Redirect1, Freeze1, Freeze2 });
        session.AskServant(overlord.Id, a.Id);
        Assert.ThrowsExactly<InvalidOperationException>(() => session.AcceptGlare(a.Id));

        a.ActionCards.Remove(Redirect1);
        session.AcceptGlare(a.Id);

        Assert.AreEqual(1, a.GlareCount);
        Assert.AreEqual(GamePhase.WaitingForOverlord, session.Phase);
    }

    [TestMethod]
    public void Glare_ResetsHand_EndsTurn_AndNextQuestionGoesToAnotherServant()
    {
        var (session, _, overlord, servants) = Start();
        var a = servants[0];
        SetHand(a, new[] { 1 }, new[] { Freeze1 });
        session.AskServant(overlord.Id, a.Id);

        session.GiveGlare(overlord.Id, a.Id);

        Assert.AreEqual(1, a.GlareCount);
        Assert.AreEqual(3, a.HintCards.Count);
        Assert.AreEqual(3, a.ActionCards.Count);
        Assert.IsNull(session.ActivePlayerId);
        Assert.AreEqual(GamePhase.WaitingForOverlord, session.Phase);
        Assert.ThrowsExactly<InvalidOperationException>(() => session.AskServant(overlord.Id, a.Id));
        session.AskServant(overlord.Id, servants[1].Id);
    }

    [TestMethod]
    public void Glare_CanHitOffTurnServant_AndOnlyOverlordCanGiveIt()
    {
        var (session, _, overlord, servants) = Start();
        session.AskServant(overlord.Id, servants[0].Id);

        Assert.ThrowsExactly<InvalidOperationException>(() => session.GiveGlare(servants[1].Id, servants[0].Id));
        session.GiveGlare(overlord.Id, servants[1].Id);

        Assert.AreEqual(1, servants[1].GlareCount);
        Assert.AreEqual(0, servants[0].GlareCount);
        Assert.AreEqual(GamePhase.WaitingForOverlord, session.Phase);
    }

    [TestMethod]
    public void Glare_WhileFreezePending_IsAllowed()
    {
        var (session, _, overlord, servants) = Start();
        SetHand(servants[1], new[] { 4, 5, 6 }, new[] { Freeze1, Freeze2, Redirect2 });
        session.AskServant(overlord.Id, servants[0].Id);
        session.PlayFreeze(servants[1].Id, Freeze1, 4, "Врёт!");

        session.GiveGlare(overlord.Id, servants[0].Id);

        Assert.IsFalse(session.MustRespondToFreeze);
        Assert.AreEqual(1, servants[0].GlareCount);
    }

    [TestMethod]
    public void NoHintsAtTurnStart_GivesImmediateGlare()
    {
        var (session, _, overlord, servants) = Start();
        servants[0].HintCards.Clear();

        session.AskServant(overlord.Id, servants[0].Id);

        Assert.AreEqual(1, servants[0].GlareCount);
        Assert.AreEqual(GamePhase.WaitingForOverlord, session.Phase);
    }

    [TestMethod]
    public void RedirectTargetWithoutHints_GetsImmediateGlare()
    {
        var (session, _, overlord, servants) = Start();
        SetHand(servants[0], new[] { 1, 2, 3 }, new[] { Redirect1, Freeze1, Freeze2 });
        servants[1].HintCards.Clear();
        session.AskServant(overlord.Id, servants[0].Id);

        session.PlayRedirect(servants[0].Id, Redirect1, 1, servants[1].Id, "он!");

        Assert.AreEqual(1, servants[1].GlareCount);
        Assert.AreEqual(GamePhase.WaitingForOverlord, session.Phase);
    }

    [TestMethod]
    public void ThirdGlare_StartsPlea_AndRejectedPleaEndsGame()
    {
        var (session, _, overlord, servants) = Start();
        var a = servants[0];
        GiveGlares(session, overlord, a, 3);

        Assert.AreEqual(GamePhase.WaitingForPlea, session.Phase);
        Assert.AreEqual(a.Id, session.PendingPleaPlayerId);
        Assert.ThrowsExactly<InvalidOperationException>(() => session.AskServant(overlord.Id, servants[1].Id));

        session.SubmitPlea(a.Id, "Пощадите, владыка, я больше не буду!");
        Assert.AreEqual("Пощадите, владыка, я больше не буду!", session.PleaText);

        session.ResolvePlea(overlord.Id, a.Id, false);

        Assert.AreEqual(GameStatus.Finished, session.Status);
        Assert.AreEqual(a.Id, session.LoserId);
    }

    [TestMethod]
    public void Plea_AcceptedWithoutSkull_SavesServant()
    {
        var (session, _, overlord, servants) = Start(4, skulls: false);
        var a = servants[0];
        GiveGlares(session, overlord, a, 3);

        session.ResolvePlea(overlord.Id, a.Id, true);

        Assert.AreEqual(GameStatus.InProgress, session.Status);
        Assert.AreEqual(2, a.GlareCount);
        Assert.AreEqual(GamePhase.WaitingForOverlord, session.Phase);
        Assert.IsNull(session.PendingPleaPlayerId);
        session.AskServant(overlord.Id, servants[1].Id);
        session.GiveGlare(overlord.Id, a.Id);
        Assert.AreEqual(GamePhase.WaitingForPlea, session.Phase);
    }

    [TestMethod]
    public void Plea_AcceptedButSkullOnCard_EndsGame()
    {
        var (session, _, overlord, servants) = Start(4, skulls: true);
        GiveGlares(session, overlord, servants[0], 3);

        session.ResolvePlea(overlord.Id, servants[0].Id, true);

        Assert.AreEqual(GameStatus.Finished, session.Status);
        Assert.AreEqual(servants[0].Id, session.LoserId);
    }

    [TestMethod]
    public void AfterGameEnd_NoActionsAllowed()
    {
        var (session, _, overlord, servants) = Start();
        GiveGlares(session, overlord, servants[0], 3);
        session.ResolvePlea(overlord.Id, servants[0].Id, false);

        Assert.ThrowsExactly<InvalidOperationException>(() => session.AskServant(overlord.Id, servants[1].Id));
        Assert.ThrowsExactly<InvalidOperationException>(() => session.GiveGlare(overlord.Id, servants[1].Id));
    }

    [TestMethod]
    public void Catalog_HasConsistentCardData()
    {
        var cards = GameCardCatalog.CreateCards();
        var actions = cards.Where(c => c.Type == CardType.Action).ToList();

        Assert.AreEqual(96, cards.Count(c => c.Type == CardType.Hint));
        Assert.AreEqual(18, actions.Count);
        Assert.IsTrue(actions.All(c => c.CanRedirect || c.CanFreeze));
        Assert.IsTrue(actions.Any(c => c.CanRedirect && c.CanFreeze));
        Assert.IsTrue(actions.Any(c => !c.HasSkull));

        var players = CreateTestPlayers(6);
        new GameSession(players, cards).StartGame(players[0].Id);
    }
}
