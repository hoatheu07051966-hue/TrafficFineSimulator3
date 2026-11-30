using TrafficFine.Business.Pricing.Domain;

namespace TrafficFine.Business.Pricing.Interfaces;

/// <summary>Lưu và truy xuất biên bản — Bảng 2.3-5 (thuộc Phân hệ 2 vì ViolationTicket thuộc Phân hệ 2).</summary>
public interface ITicketRepository
{
    void Add(ViolationTicket ticket);
    ViolationTicket? FindById(string ticketId);
    List<ViolationTicket> FindByCccd(string cccd);
    ViolationTicket? FindByRecordId(string recordId);
    void Update(ViolationTicket ticket);
    List<ViolationTicket> GetAll();
}
