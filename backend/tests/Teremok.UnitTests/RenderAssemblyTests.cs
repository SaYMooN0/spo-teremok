using Teremok.Recordings.Core;
using Teremok.Recordings.Database;
using Teremok.SharedCore.work;

namespace Teremok.UnitTests;

public sealed class RenderAssemblyTests
{
    private readonly PublishedContent _content;
    private readonly PublicationSelection[] _rows;
    private readonly PublicationAudio[] _audio;
    private readonly RenderCreation _creation;

    public RenderAssemblyTests() {
        ContentRole mouse = new(Guid.NewGuid(), "Мышка");
        ContentRole frog = new(Guid.NewGuid(), "Лягушка");
        ContentFragment first = new(Guid.NewGuid(), frog.Id, "Кто-кто в теремочке живёт?", 4);
        ContentFragment second = new(Guid.NewGuid(), mouse.Id, "Я, мышка-норушка!", 2);
        ContentFragment third = new(Guid.NewGuid(), frog.Id, "Пусти и меня.", 3);
        _content = new PublishedContent(Guid.NewGuid(), "Теремок", DateTimeOffset.UnixEpoch, [mouse, frog],
            [new(Guid.NewGuid(), "Встреча", [first, second]), new(Guid.NewGuid(), "Просьба", [third])]);
        PublicationSelection mousePublication = new(Guid.NewGuid(), mouse.Id);
        PublicationSelection frogPublication = new(Guid.NewGuid(), frog.Id);
        _rows = [frogPublication, mousePublication];
        _audio = [
            new(mousePublication.Id, second.Id, "second.mp3"),
            new(frogPublication.Id, third.Id, "third.mp3"),
            new(frogPublication.Id, first.Id, "first.mp3")
        ];
        _creation = new RenderCreation(_content.WorkId, [mousePublication.Id, frogPublication.Id], "mp3", false);
    }

    [Fact]
    public void AssemblyFollowsTheOrderOfSegmentsAndFragments() {
        var assembly = RenderAssembly.Build(_creation, _content, _rows, _audio).AsSuccess();

        var track = Assert.Single(assembly.Manifest);
        Assert.Null(track.SegmentId);
        Assert.Equal(new[] { "first.mp3", "second.mp3", "third.mp3" }, track.InputKeys);
        Assert.Equal(_rows[0].Id, assembly.Selections[_rows[0].RoleId]);
        Assert.Equal(_rows[1].Id, assembly.Selections[_rows[1].RoleId]);
    }

    [Fact]
    public void SplitAssemblyKeepsTracksGroupedBySegment() {
        var assembly = RenderAssembly.Build(_creation with { SplitBySegment = true }, _content, _rows, _audio).AsSuccess();

        Assert.Collection(assembly.Manifest,
            first => {
                Assert.Equal(_content.Segments[0].Id, first.SegmentId);
                Assert.Equal(new[] { "first.mp3", "second.mp3" }, first.InputKeys);
            },
            second => {
                Assert.Equal(_content.Segments[1].Id, second.SegmentId);
                Assert.Equal(new[] { "third.mp3" }, second.InputKeys);
            });
    }

    [Fact]
    public void RejectsMultiplePublicationsForOneRole() {
        PublicationSelection[] rows = [_rows[0], _rows[1] with { RoleId = _rows[0].RoleId }];

        Assert.True(RenderAssembly.Build(_creation, _content, rows, _audio).IsErr(out var error));
        Assert.Equal("recordings.invalid_selections", error.Code);
    }

    [Fact]
    public void RejectsAnUnavailablePublication() {
        Assert.True(RenderAssembly.Build(_creation, _content, [_rows[0]], _audio).IsErr(out var error));
        Assert.Equal("recordings.invalid_selections", error.Code);
    }

    [Fact]
    public void RejectsAFragmentAssignedToTheWrongPublication() {
        PublicationAudio[] audio = [_audio[0] with { PublicationId = _rows[0].Id }, _audio[1], _audio[2]];

        Assert.True(RenderAssembly.Build(_creation, _content, _rows, audio).IsErr(out var error));
        Assert.Equal("recordings.incomplete_publication", error.Code);
    }

    [Fact]
    public void RejectsExtraAudioThatDoesNotBelongToTheWork() {
        PublicationAudio[] audio = [.. _audio, new(_rows[0].Id, Guid.NewGuid(), "extra.mp3")];

        Assert.True(RenderAssembly.Build(_creation, _content, _rows, audio).IsErr(out var error));
        Assert.Equal("recordings.incomplete_publication", error.Code);
    }
}
