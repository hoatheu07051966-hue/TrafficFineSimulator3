using TrafficFine.Business.Pricing.Domain;

namespace TrafficFine.Core.Interfaces;

/// <summary>Lưu và truy xuất biên bản — Bảng 2.3-5.</summary>
public interface ITicketRepository
{
    void Add(ViolationTicket ticket);
    ViolationTicket? FindById(string ticketId);
    List<ViolationTicket> FindByCccd(string cccd);
    ViolationTicket? FindByRecordId(string recordId);
    void Update(ViolationTicket ticket);
    List<ViolationTicket> GetAll();
}
