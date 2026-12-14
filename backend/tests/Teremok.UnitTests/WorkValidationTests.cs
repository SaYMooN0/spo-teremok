using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;

namespace Teremok.UnitTests;

public sealed class WorkValidationTests
{
    [Fact]
    public void CompleteWorkTrimsFieldsAndCountsFragmentWords() {
        var document = new WorkDocumentRequest("  Теремок  ", " Автор ", null,
            [new(" mouse ", " Мышка ")],
            [new(" meeting ", " Встреча ", [new(" line ", " mouse ", "  Кто-кто в теремочке живёт?  ")])]);

        var work = document.Validate(complete: true).AsSuccess();

        Assert.Equal(("Теремок", "Автор", ""), (work.Title, work.Author, work.Description));
        Assert.Equal(new RoleInput("mouse", "Мышка"), Assert.Single(work.Roles));
        var segment = Assert.Single(work.Segments);
        Assert.Equal(("meeting", "Встреча"), (segment.Key, segment.Title));
        Assert.Equal(new FragmentInput("line", "mouse", "Кто-кто в теремочке живёт?", 4), Assert.Single(segment.Fragments));
    }

    [Fact]
    public void DraftMayOmitRolesAndSegmentsRequiredForPublication() {
        var document = new WorkDocumentRequest("Теремок", "Автор", null, null, null);

        var draft = document.Validate().AsSuccess();
        Assert.Empty(draft.Roles);
        Assert.Empty(draft.Segments);
        Assert.True(document.Validate(complete: true).IsErr(out var error));
        Assert.Equal<(string Code, string? Field)>([("validation.required", "roles"), ("validation.required", "segments")],
            error.Flatten().Select(item => (item.Code, item.Field)));
    }

    [Fact]
    public void CompleteWorkReportsDuplicateFragmentKeysAndRoleErrorsAtTheirFields() {
        var document = new WorkDocumentRequest("Теремок", "Автор", null, [new("mouse", "Мышка")],
            [new("one", "Первая", [new("line", "frog", "Реплика")]),
                new("two", "Вторая", [new("line", "frog", "...")])]);

        Assert.True(document.Validate(complete: true).IsErr(out var error));
        Assert.All(error.Flatten(), item => Assert.Equal(ErrCategory.Validation, item.Category));
        Assert.Equal<(string Code, string? Field)>([
            ("content.unknown_role", "segments[0].fragments[0].roleKey"),
            ("content.duplicate_key", "segments[1].fragments[0].key"),
            ("content.unknown_role", "segments[1].fragments[0].roleKey"),
            ("validation.required", "segments[1].fragments[0].text"),
            ("content.unused_role", "roles[0].key")
        ], error.Flatten().Select(item => (item.Code, item.Field)));
    }

    [Fact]
    public void ImportEnforcesRecordingLengthAndSchemaVersion() {
        var document = new WorkImportDocument(2, "teremok", "Теремок", "Автор", null, [new("mouse", "Мышка")],
            [new("meeting", "Встреча", [new("line", "mouse", string.Join(" ", Enumerable.Repeat("слово", 1201)))])]);

        Assert.True(document.Validate().IsErr(out var error));
        Assert.Equal<(string Code, string? Field)>([
            ("content.unsupported_schema_version", "schemaVersion"),
            ("content.fragment_too_long", "segments[0].fragments[0].text")
        ], error.Flatten().Select(item => (item.Code, item.Field)));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("[Подходит к двери.] Коридорный! Коридорный! [Ответа нет.]", 2)]
    [InlineData("Да[смеётся]нет", 2)]
    [InlineData("[Тишина.]", 0)]
    [InlineData("Открытая [скобка", 2)]
    [InlineData("… — 🎙️", 0)]
    [InlineData("Кто‑то l’esprit e\u0301tage Ⅷ 2026", 5)]
    [InlineData("слово--слово; 𐐀𐐁", 3)]
    public void WordCountRecognizesUnicodeWordsAndInternalJoiners(string text, int count) =>
        Assert.Equal(count, WorkWords.Count(text));
}
