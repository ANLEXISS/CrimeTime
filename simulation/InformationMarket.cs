namespace CrimeTime.Simulation;

public sealed class InformationOffer
{
    public InformationOffer(string id, string sellerId, string targetId, string workplaceId, string topic, string summary, decimal price, float reliability, int createdAtMinute)
    {
        Id = id;
        SellerId = sellerId;
        TargetId = targetId;
        WorkplaceId = workplaceId;
        Topic = topic;
        Summary = summary;
        Price = price;
        Reliability = reliability;
        CreatedAtMinute = createdAtMinute;
    }

    public string Id { get; }
    public string SellerId { get; }
    public string TargetId { get; }
    public string WorkplaceId { get; }
    public string Topic { get; }
    public string Summary { get; }
    public decimal Price { get; }
    public float Reliability { get; }
    public int CreatedAtMinute { get; }
    public bool Available { get; set; } = true;
}

public sealed record InformationTransaction(
    long Sequence,
    int TotalMinute,
    string OfferId,
    string BuyerId,
    string SellerId,
    string TargetId,
    decimal Amount);

/// <summary>
/// A small, auditable information exchange. It creates memory for the buyer;
/// it does not invent a new fact or bypass the world state.
/// </summary>
public sealed class InformationMarket
{
    private long _offerSequence;
    private long _transactionSequence;
    private long _eventSequence;

    public List<InformationOffer> Offers { get; } = new();
    public List<InformationTransaction> Transactions { get; } = new();
    public List<WorldEvent> Events { get; } = new();

    public bool CreateFormerEmployeeOffer(
        CityWorld city,
        WorldClock clock,
        string sellerId,
        string targetId,
        string topic,
        string summary,
        decimal price,
        out InformationOffer? offer,
        out string error)
    {
        offer = null;
        error = string.Empty;
        if (!city.Residents.TryGetValue(sellerId, out Resident? seller)) return Fail("Vendeur inconnu.", out error);
        if (!city.Residents.TryGetValue(targetId, out Resident? target)) return Fail("Cible inconnue.", out error);
        if (sellerId == targetId) return Fail("Le vendeur et la cible doivent être différents.", out error);
        if (string.IsNullOrWhiteSpace(topic) || string.IsNullOrWhiteSpace(summary)) return Fail("Le sujet et le résumé sont obligatoires.", out error);
        if (price < 0m) return Fail("Le prix ne peut pas être négatif.", out error);
        if (target.WorkplaceBuildingId is null) return Fail("La cible n'a pas de lieu de travail exploitable.", out error);

        EmploymentRecord? formerEmployment = seller.EmploymentHistory
            .Where(record => !record.IsActive && record.BuildingId == target.WorkplaceBuildingId)
            .OrderByDescending(record => record.EndedAtMinute)
            .FirstOrDefault();
        if (formerEmployment is null)
            return Fail("Le vendeur n'a pas d'ancien emploi correspondant au lieu de travail de la cible.", out error);

        int elapsedSinceLeaving = Math.Max(0, clock.TotalMinutes - (formerEmployment.EndedAtMinute ?? clock.TotalMinutes));
        float reliability = Math.Clamp(0.85f - elapsedSinceLeaving / 1440f * 0.01f, 0.35f, 0.85f);
        offer = new InformationOffer($"info-offer-{++_offerSequence}", sellerId, targetId, target.WorkplaceBuildingId, topic, summary, price, reliability, clock.TotalMinutes);
        Offers.Add(offer);
        return true;
    }

    public bool Buy(
        CityWorld city,
        NpcKnowledgeSystem knowledge,
        WorldClock clock,
        string buyerId,
        string offerId,
        out InformationTransaction? transaction,
        out string error)
    {
        transaction = null;
        error = string.Empty;
        if (!city.Residents.TryGetValue(buyerId, out Resident? buyer)) return Fail("Acheteur inconnu.", out error);
        InformationOffer? offer = Offers.FirstOrDefault(item => item.Id == offerId);
        if (offer is null) return Fail("Offre inconnue.", out error);
        if (!offer.Available) return Fail("Cette offre a déjà été vendue.", out error);
        if (offer.SellerId == buyerId) return Fail("Le vendeur ne peut pas acheter sa propre offre.", out error);
        if (buyer.PersonalCash < offer.Price) return Fail("Fonds insuffisants.", out error);
        if (!city.Residents.TryGetValue(offer.SellerId, out Resident? seller)) return Fail("Vendeur introuvable.", out error);
        if (!city.Residents.ContainsKey(offer.TargetId)) return Fail("Cible introuvable.", out error);

        buyer.PersonalCash -= offer.Price;
        seller.PersonalCash += offer.Price;
        offer.Available = false;
        transaction = new InformationTransaction(++_transactionSequence, clock.TotalMinutes, offer.Id, buyerId, offer.SellerId, offer.TargetId, offer.Price);
        Transactions.Add(transaction);

        WorldEvent worldEvent = new(++_eventSequence, clock.Day, clock.MinuteOfDay, "paid_information", offer.SellerId, offer.TargetId,
            $"{seller.Name} vend à {buyer.Name} une information sur {offer.TargetId} : {offer.Summary}", false)
        {
            LocationId = offer.WorkplaceId
        };
        Events.Add(worldEvent);
        knowledge.Learn(buyerId, worldEvent, clock.TotalMinutes, offer.Reliability, $"source rémunérée : {offer.Topic}");
        return true;
    }

    public WorldEvent RecordEmploymentEnded(Resident resident, EmploymentRecord employment, WorldClock clock)
    {
        WorldEvent worldEvent = new(++_eventSequence, clock.Day, clock.MinuteOfDay, "employment_ended", resident.Id, null,
            $"{resident.Name} quitte son emploi à {employment.BuildingId}.", false)
        {
            LocationId = employment.BuildingId
        };
        Events.Add(worldEvent);
        return worldEvent;
    }

    public void Restore(IEnumerable<InformationOffer> offers, IEnumerable<InformationTransaction> transactions, IEnumerable<WorldEvent> events, long offerSequence, long transactionSequence, long eventSequence)
    {
        Offers.Clear();
        Offers.AddRange(offers);
        Transactions.Clear();
        Transactions.AddRange(transactions);
        Events.Clear();
        Events.AddRange(events);
        _offerSequence = offerSequence;
        _transactionSequence = transactionSequence;
        _eventSequence = eventSequence;
    }

    private static bool Fail(string message, out string error)
    {
        error = message;
        return false;
    }
}
