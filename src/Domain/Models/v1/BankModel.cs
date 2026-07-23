using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class BankModel
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public CardType Card { get; private set; }

    private BankModel(string name, CardType card)
    {
        Id = Guid.NewGuid();
        Name = name;
        Card = card;
    }

    public static BankModel Create(string name, CardType card)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome do banco é obrigatório.", nameof(name));
        }

        return new BankModel(name.Trim(), card);
    }

    public static BankModel Restore(Guid id, string name, CardType card)
    {
        return new BankModel(name.Trim(), card) { Id = id };
    }
}
