using MegaCrit.Sts2.Core.Models;

namespace LadyAvalon.Mechanics.Petals;

// Future cards such as Flower Arrow can implement this without being Status cards.
public interface IPetalCard { }

public static class PetalIdentity
{
    public static bool IsPetal(CardModel card) => card is IPetalCard;

    public static CardModel[] SelectPetals(IEnumerable<CardModel> cards) =>
        cards.Where(IsPetal).ToArray();
}

