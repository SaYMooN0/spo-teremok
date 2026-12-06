using Teremok.DraftRecordings.Application.endpoints.publications;
using Teremok.DraftRecordings.Core;
using Teremok.SharedCore.ids;
using Teremok.SharedCore.work;

namespace Teremok.UnitTests;

public sealed class PublicationSelectionTests
{
    private readonly RoleDetails _role = new(Guid.NewGuid(), Guid.NewGuid(), "Мышка", [Guid.NewGuid(), Guid.NewGuid()]);

    [Fact]
    public void OrdersTheSelectedTakeForEachFragmentByPublishedRoleOrder() {
        var first = TakeFor(_role.FragmentIds[0]);
        var second = TakeFor(_role.FragmentIds[1]);

        var ordered = PublicationSelection.OrderByFragment(_role, [second, first], requestedCount: 2);

        Assert.Equal(new[] { first, second }, ordered);
    }

    [Fact]
    public void RejectsASelectionWhenARequestedTakeDisappeared() {
        Take[] selected = [TakeFor(_role.FragmentIds[0]), TakeFor(_role.FragmentIds[1])];

        Assert.Null(PublicationSelection.OrderByFragment(_role, selected, requestedCount: 3));
    }

    [Fact]
    public void RejectsASelectionThatOmitsAFragment() {
        Assert.Null(PublicationSelection.OrderByFragment(_role, [TakeFor(_role.FragmentIds[0])], requestedCount: 1));
    }

    [Fact]
    public void RejectsTwoTakesForTheSameFragment() {
        Take[] selected = [TakeFor(_role.FragmentIds[0]), TakeFor(_role.FragmentIds[0])];

        Assert.Null(PublicationSelection.OrderByFragment(_role, selected, requestedCount: 2));
    }

    [Fact]
    public void RejectsAFragmentOutsideTheRole() {
        Take[] selected = [TakeFor(_role.FragmentIds[0]), TakeFor(Guid.NewGuid())];

        Assert.Null(PublicationSelection.OrderByFragment(_role, selected, requestedCount: 2));
    }

    private Take TakeFor(Guid fragmentId) {
        var id = Guid.NewGuid();
        return new Take(id, UserId.Create(Guid.NewGuid()).AsSuccess(), _role.WorkId, _role.Id, fragmentId,
            TakeName.Create("Дубль").AsSuccess(), $"drafts/{id}.mp3", AudioFormat.Create("mp3").AsSuccess(),
            2000, 1024, DateTimeOffset.UnixEpoch);
    }
}
