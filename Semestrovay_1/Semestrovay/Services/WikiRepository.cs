using Semestrovay.ORM;
using Semestrovay.Models;

namespace Semestrovay.Services;

public sealed class WikiRepository(IOrmContext orm)
{
    public Task<IReadOnlyList<GameCard>> Cards() => orm.GetAllAsync<GameCard>("GameCards");
    public Task<IReadOnlyList<GameRule>> Rules() => orm.GetAllAsync<GameRule>("GameRules");
    public Task<IReadOnlyList<User>> Users() => orm.GetAllAsync<User>("Users");
    public Task<IReadOnlyList<Favorite>> Favorites() => orm.GetAllAsync<Favorite>("Favorites");

    public Task AddCard(GameCard card) => orm.InsertAsync("GameCards", card);
    public Task UpdateCard(int id, GameCard card) => orm.UpdateAsync("GameCards", id, card);
    public Task DeleteCard(int id) => orm.DeleteAsync("GameCards", id);

    public Task AddRule(GameRule rule) => orm.InsertAsync("GameRules", rule);
    public Task UpdateRule(int id, GameRule rule) => orm.UpdateAsync("GameRules", id, rule);
    public Task DeleteRule(int id) => orm.DeleteAsync("GameRules", id);

    public Task AddUser(User user) => orm.InsertAsync("Users", user);
    public Task AddFavorite(Favorite favorite) => orm.InsertAsync("Favorites", favorite);
    public Task DeleteFavorite(int id) => orm.DeleteAsync("Favorites", id);
}
