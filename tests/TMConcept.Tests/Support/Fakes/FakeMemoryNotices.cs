using TMConcept.Core.Models;

namespace TMConcept.Tests.Fakes;

/// <summary>Keeps every memory notice.</summary>
internal sealed class FakeMemoryNotices : IMemoryNotices
{
    public List<MemoryNotice> Notices { get; } = [];

    public IReadOnlyList<MemoryNoticeKind> Kinds => Notices.Select(n => n.Kind).ToList();

    public IReadOnlyList<MemoryPlacement> Placed => Notices.Where(n => n.Kind == MemoryNoticeKind.Placed).Select(n => n.Placement).ToList();

    public void Report(MemoryNotice notice) => Notices.Add(notice);
}
