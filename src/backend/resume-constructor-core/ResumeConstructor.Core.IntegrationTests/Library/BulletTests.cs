using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using ResumeConstructor.Core.IntegrationTests.Domain;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes that add, edit and delete a bullet: its text comes back as it was typed, in the one stored
/// form, and a text or a link that breaks a rule is stored nowhere. The order of the bullets is proved by
/// <see cref="LibraryOrderTests"/>, and that another user gets nothing by a walk over every route.
/// </summary>
public sealed class BulletTests
{
    /// <summary>Gets runs that say nothing, each as the members of the body.</summary>
    public static TheoryData<string> BodiesWithoutAText
    {
        get
        {
            return
            [
                "",
                "\"runs\":[]",
                "\"runs\":[{\"text\":\"\",\"bold\":false}]",
                "\"runs\":[{\"text\":\"\",\"bold\":true,\"link\":\"https://example.test\"}]",
                "\"runs\":[{\"text\":\" \\t\\r\\n\",\"bold\":false},{\"text\":\"\\u00A0\",\"bold\":true}]",
            ];
        }
    }

    /// <summary>
    /// A new bullet with bold words and a link answers 200 with the bullet, its new id and the version 1, and stands at
    /// the end of the bullets of its role in the library. It is one change set.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostBullet_BoldWordsAndALink_AnswersTheStoredBullet()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer added = await PostAsync(
                client: client,
                roleId: filled.RoleIds[0],
                runs:
                [
                    LibraryCalls.Run(text: "Cut the build from "),
                    LibraryCalls.Run(text: "40 to 4 minutes", bold: true),
                    LibraryCalls.Run(text: ", see "),
                    LibraryCalls.Run(text: "the write-up", link: "https://example.test/build?a=1&b=2#end"),
                ]);
        JsonObject[] bullets = await ReadBulletsAsync(client: client);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        added.IsNoStore.ShouldBeTrue();
        Guid id = added.Body["id"].ShouldNotBeNull().GetValue<Guid>();
        added.ShouldHoldJson(expected: $$"""
                {
                  "id": "{{id}}",
                  "version": 1,
                  "createdAt": "{{added.Body["createdAt"]}}",
                  "runs": [
                    { "text": "Cut the build from ", "bold": false },
                    { "text": "40 to 4 minutes", "bold": true },
                    { "text": ", see ", "bold": false },
                    { "text": "the write-up", "bold": false, "link": "https://example.test/build?a=1&b=2#end" }
                  ]
                }
                """);
        IdsOf(items: bullets).ShouldBe(expected: [.. filled.BulletIds, id]);
        bullets[2].ToJsonString().ShouldBe(expected: added.Body.ToJsonString());
        IReadOnlyList<string> after = await ReadRowsAsync(factory: factory, filled: filled);
        foreach (string table in (string[])["library_item", "change_set", "change_entry"])
        {
            StoredLibraryRows.CountOf(rows: after, table: table).ShouldBe(
                    expected: StoredLibraryRows.CountOf(rows: before, table: table) + 1,
                    customMessage: table);
        }
    }

    /// <summary>
    /// A text that looks like code, has signs of its own in a markup, or is written from right to left comes back sign
    /// by sign as it was typed, in the answer and in the library.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("<b>Led</b> & <script>alert(1)</script>")]
    [InlineData("&lt;b&gt; &amp; &#39;")]
    [InlineData("**Led** _a_ [team](https://example.test)")]
    [InlineData("{{years.total}} and {{x}}")]
    [InlineData("Said \"it's done\" in C:\\new\\table")]
    [InlineData("'; DROP TABLE library_item; --")]
    [InlineData("Shipped \U0001F469\U0001F3FD\u200D\U0001F4BB \U0001F1EA\U0001F1F8 e\u0301")]
    [InlineData("\u0623\u062F\u0627\u0631 \u0641\u0631\u064A\u0642\u0627 \u200F(5)")]
    public async Task PostBullet_TextThatLooksLikeCode_ComesBackAsTyped(string text)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);

        LibraryAnswer added = await PostAsync(
                client: client,
                roleId: filled.RoleIds[0],
                runs: [LibraryCalls.Run(text: text, bold: true)]);
        JsonObject[] bullets = await ReadBulletsAsync(client: client);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        foreach (JsonObject bullet in (JsonObject[])[added.Body, bullets[2]])
        {
            JsonNode run = RunsOf(bullet: bullet).ShouldHaveSingleItem().ShouldNotBeNull();
            run["text"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: text);
        }
    }

    /// <summary>Neighbours with the same marks are answered as one run, and an empty run is left out.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostBullet_RunsThatBelongTogether_AreAnsweredJoined()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);

        LibraryAnswer added = await PostAsync(
                client: client,
                roleId: filled.RoleIds[0],
                runs:
                [
                    LibraryCalls.Run(text: "Bu", bold: true),
                    LibraryCalls.Run(text: "ilt", bold: true),
                    LibraryCalls.Run(text: ""),
                    LibraryCalls.Run(text: " th"),
                    LibraryCalls.Run(text: "", bold: true, link: "https://example.test"),
                    LibraryCalls.Run(text: "is "),
                    LibraryCalls.Run(text: "pa", link: "https://example.test"),
                    LibraryCalls.Run(text: "ge", link: "https://example.test"),
                ]);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        ShouldHoldRuns(
                answer: added,
                expected:
                [
                    LibraryCalls.Run(text: "Built", bold: true),
                    LibraryCalls.Run(text: " this "),
                    LibraryCalls.Run(text: "page", link: "https://example.test"),
                ]);
    }

    /// <summary>
    /// A bullet is one paragraph: a line break, a tab and a stretch of blanks become one blank, also over the edge of
    /// two runs, and no blank is left at the ends.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostBullet_LineBreaksAndBlanks_BecomeSingleBlanks()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);

        LibraryAnswer added = await PostAsync(
                client: client,
                roleId: filled.RoleIds[0],
                runs:
                [
                    LibraryCalls.Run(text: "\n  Built\r\nit\t\tall "),
                    LibraryCalls.Run(text: " \u00A0alone\u2028", bold: true),
                ]);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        ShouldHoldRuns(
                answer: added,
                expected: [LibraryCalls.Run(text: "Built it all "), LibraryCalls.Run(text: "alone", bold: true)]);
    }

    /// <summary>
    /// A bullet without a text answers 400 with the field error <c>Required</c> on <c>runs</c>, from the add and from
    /// the edit, and nothing is stored: no list, an empty list, an empty run and blanks only.
    /// </summary>
    /// <param name="members">The member of the body that holds the text, as JSON.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(BodiesWithoutAText))]
    public async Task PostBullet_NothingToStore_Answers400Required(string members)
    {
        IReadOnlyList<LibraryAnswer> answers = await ShouldStoreNothingAsync(members: members);

        foreach (LibraryAnswer answer in answers)
        {
            answer.ShouldNameTheFields(expected: ["runs Required"]);
        }
    }

    /// <summary>
    /// A run that is nothing answers 400 with a field error on <c>runs</c>, alone and beside a run with a text, and
    /// never 500.
    /// </summary>
    /// <param name="members">The member of the body that holds the text, as JSON.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("\"runs\":[null]")]
    [InlineData("\"runs\":[{\"text\":\"Built it\",\"bold\":false},null]")]
    public async Task PostBullet_NullRun_Answers400(string members)
    {
        IReadOnlyList<LibraryAnswer> answers = await ShouldStoreNothingAsync(members: members);

        foreach (LibraryAnswer answer in answers)
        {
            answer.ShouldNameTheFields(expected: ["runs Invalid"]);
        }
    }

    /// <summary>A body whose list of runs is nothing answers 400 as one without a list does, and never 500.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostBullet_RunsAreNull_Answers400()
    {
        IReadOnlyList<LibraryAnswer> answers = await ShouldStoreNothingAsync(members: "\"runs\":null");

        foreach (LibraryAnswer answer in answers)
        {
            answer.ShouldNameTheFields(expected: ["runs Required"]);
        }
    }

    /// <summary>
    /// A run that is not the one of the contract answers 400 without a code, and never 500: a text or a mark that is
    /// nothing, is left out or has another type, and a list that is none.
    /// </summary>
    /// <param name="members">The member of the body that holds the text, as JSON.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("\"runs\":[{\"text\":null,\"bold\":false}]")]
    [InlineData("\"runs\":[{\"text\":null}]")]
    [InlineData("\"runs\":[{\"bold\":false}]")]
    [InlineData("\"runs\":[{\"text\":1,\"bold\":false}]")]
    [InlineData("\"runs\":[{\"text\":\"Built it\"}]")]
    [InlineData("\"runs\":[{\"text\":\"Built it\",\"bold\":null}]")]
    [InlineData("\"runs\":[{\"text\":\"Built it\",\"bold\":false,\"link\":1}]")]
    [InlineData("\"runs\":[\"Built it\"]")]
    [InlineData("\"runs\":\"Built it\"")]
    [InlineData("\"runs\":{}")]
    public async Task PostBullet_RunDoesNotBind_Answers400WithoutACode(string members)
    {
        IReadOnlyList<LibraryAnswer> answers = await ShouldStoreNothingAsync(members: members);

        foreach (LibraryAnswer answer in answers)
        {
            answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest, customMessage: answer.Text);
            answer.Code.ShouldBeNull();
        }
    }

    /// <summary>
    /// A text with a control character answers 400 with a field error on <c>runs</c>. Half of a surrogate pair is no
    /// text of a JSON body at all, so its answer is 400 without a code. Neither is stored.
    /// </summary>
    /// <param name="character">The character as a JSON text writes it.</param>
    /// <param name="hasAField">Whether the answer names the field.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("\\u0000", true)]
    [InlineData("\\u0007", true)]
    [InlineData("\\u007F", true)]
    [InlineData("\\uD83D", false)]
    [InlineData("\\uDE00\\uD83D", false)]
    public async Task PostBullet_RefusedCharacter_Answers400(string character, bool hasAField)
    {
        IReadOnlyList<LibraryAnswer> answers = await ShouldStoreNothingAsync(
                members: $"\"runs\":[{{\"text\":\"Built {character} it\",\"bold\":false}}]");

        foreach (LibraryAnswer answer in answers)
        {
            if (hasAField)
            {
                answer.ShouldNameTheFields(expected: ["runs Invalid"]);
                continue;
            }

            answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest, customMessage: answer.Text);
            answer.Code.ShouldBeNull();
        }
    }

    /// <summary>
    /// Every address that <see cref="LinkAddressTests"/> names goes through the real routes. An allowed one is stored
    /// and comes back as it was sent. A refused one, such as one that runs code, one that hides a sign in its scheme
    /// and a mail link that could reach a second person, answers 400 with a field error on <c>runs.link</c> from the
    /// add and from the edit, and is in no row of the library.
    /// </summary>
    /// <param name="test">The test of the rule whose rows are the addresses.</param>
    /// <param name="isAllowed">Whether the addresses are allowed.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(nameof(LinkAddressTests.IsTextLink_AllowedAddress_IsTrue), true)]
    [InlineData(nameof(LinkAddressTests.IsTextLink_RefusedAddress_IsFalse), false)]
    public async Task PostBullet_LinkAddress_IsStoredOrRefused(string test, bool isAllowed)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);
        string[] addresses = AddressesOf(test: test);

        foreach (string address in addresses)
        {
            JsonObject[] runs = [LibraryCalls.Run(text: "See "), LibraryCalls.Run(text: "this", link: address)];
            LibraryAnswer added = await PostAsync(client: client, roleId: filled.RoleIds[0], runs: runs);
            if (isAllowed)
            {
                added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: address);
                ShouldHoldRuns(answer: added, expected: runs);
                continue;
            }

            LibraryAnswer edited = await PutAsync(client: client, id: filled.BulletIds[0], version: 1, runs: runs);
            added.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest, customMessage: address);
            added.ShouldNameTheFields(expected: ["runs.link Invalid"]);
            edited.ShouldNameTheFields(expected: ["runs.link Invalid"]);
        }

        addresses.Length.ShouldBeGreaterThan(expected: 10);
        JsonObject[] bullets = await ReadBulletsAsync(client: client);
        bullets.Length.ShouldBe(expected: isAllowed ? addresses.Length + 2 : 2);
        if (!isAllowed)
        {
            (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
        }
    }

    /// <summary>
    /// One more than a bullet may hold answers 400 with the limit, from the add and from the edit, and nothing is
    /// stored: 2,001 signs, 81 runs, 4,001 signs together with the addresses, and an address of 1,001 signs.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostBullet_TooLong_Answers400WithTheLimit()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);
        (JsonObject[] Runs, string Error)[] samples =
        [
            ([LibraryCalls.Run(text: new string(c: 'a', count: 2001))], "runs TooLong 2000"),
            (AlternatingRuns(count: 81, length: 24), "runs TooLong 80"),
            (
                    [
                        LibraryCalls.Run(text: new string(c: 'a', count: 1998), link: AddressOf(length: 1000)),
                        LibraryCalls.Run(text: "b", link: AddressOf(length: 980)),
                        LibraryCalls.Run(text: "c", link: AddressOf(length: 21)),
                    ],
                    "runs TooLong 4000"),
            ([LibraryCalls.Run(text: "a", link: AddressOf(length: 1001))], "runs.link TooLong 1000"),
        ];

        foreach ((JsonObject[] runs, string error) in samples)
        {
            LibraryAnswer added = await PostAsync(client: client, roleId: filled.RoleIds[0], runs: runs);
            LibraryAnswer edited = await PutAsync(client: client, id: filled.BulletIds[0], version: 1, runs: runs);

            added.ShouldNameTheFields(expected: [error]);
            edited.ShouldNameTheFields(expected: [error]);
        }

        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// The greatest bullet is stored and comes back as it was sent: 2,000 signs in 80 runs with 2,000 signs of
    /// addresses, where nearly every sign takes three bytes, which is the most that one sign can take. So no bullet
    /// that is allowed meets the limit of the size of a body.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostBullet_TheGreatestBullet_FitsIntoTheBodyLimit()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        JsonObject[] runs = AlternatingRuns(count: 80, length: 25);
        runs[0]["link"] = AddressOf(length: 1000, filler: WideSign);
        runs[1]["link"] = AddressOf(length: 1000, filler: WideSign);
        string json = LibraryCalls.AddBulletBody(runs: runs).ToJsonString(options: _unescaped);

        LibraryAnswer added = await LibraryCalls.SendTextAsync(
                client: client,
                method: HttpMethod.Post,
                address: LibraryCalls.BulletsOf(roleId: filled.RoleIds[0]),
                json: json);

        Encoding.UTF8.GetByteCount(s: json).ShouldBeInRange(from: 13_500, to: 16_384);
        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        ShouldHoldRuns(
                answer: added,
                expected: [.. runs.Select(selector: run => run.DeepClone().AsObject())]);
    }

    /// <summary>A role with 200 bullets takes no other: the answer is 409 with the code <c>ListFull</c>.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostBullet_RoleWith200Bullets_Answers409ListFull()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: 198);
        BulletValues values = BulletValues.Check(runs: [new TextRun(text: "Built it", isBold: false, link: null)])
                .Values.ShouldNotBeNull();
        await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: filled.LibraryId,
                action: ChangeAction.BulletAdded,
                change: library => seeds.Select(selector: seed =>
                        library.Add(parentId: filled.RoleIds[0], seed: seed, values: values)).ToArray()[^1]);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await PostAsync(
                client: client,
                roleId: filled.RoleIds[0],
                runs: [LibraryCalls.Run(text: "One more")]);

        answer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ListFull");
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A bullet cannot be added to a role that was deleted, alone or with its job, nor can its bullets be ordered: the
    /// answer is the 404 of a role that never was, and nothing is stored.
    /// </summary>
    /// <param name="withItsJob">Whether the whole job is deleted.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PostBullet_UnderADeletedRole_Answers404(bool withItsJob)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        LibraryChangeResult deleted = await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: filled.LibraryId,
                action: withItsJob ? ChangeAction.JobDeleted : ChangeAction.RoleDeleted,
                change: library => withItsJob
                        ? library.Delete<Job>(id: filled.JobIds[0], version: 1, deletedAt: _deletedAt)
                        : library.Delete<Role>(id: filled.RoleIds[0], version: 1, deletedAt: _deletedAt));
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer unknown = await PostAsync(
                client: client,
                roleId: Guid.NewGuid(),
                runs: [LibraryCalls.Run(text: "Added it")]);
        LibraryAnswer added = await PostAsync(
                client: client,
                roleId: filled.RoleIds[0],
                runs: [LibraryCalls.Run(text: "Added it")]);
        LibraryAnswer ordered = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: $"{LibraryCalls.BulletsOf(roleId: filled.RoleIds[0])}/order",
                body: LibraryCalls.OrderBody(ids: [filled.BulletIds[1], filled.BulletIds[0]]));

        deleted.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        unknown.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        added.WithoutTheTraceId().ShouldBe(expected: unknown.WithoutTheTraceId());
        ordered.WithoutTheTraceId().ShouldBe(expected: unknown.WithoutTheTraceId());
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// An edit with the version the user saw answers the next version and the new text. The bullet keeps its id and
    /// its place, and the other bullet stays as it was.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutBullet_SeenVersion_KeepsTheIdAndThePlace()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        JsonObject[] before = await ReadBulletsAsync(client: client);

        LibraryAnswer edited = await PutAsync(
                client: client,
                id: filled.BulletIds[0],
                version: 1,
                runs: [LibraryCalls.Run(text: "Changed "), LibraryCalls.Run(text: "it", bold: true)]);
        JsonObject[] after = await ReadBulletsAsync(client: client);

        edited.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: edited.Text);
        edited.IsNoStore.ShouldBeTrue();
        edited.ShouldHoldJson(expected: $$"""
                {
                  "id": "{{filled.BulletIds[0]}}",
                  "version": 2,
                  "createdAt": "{{LibraryCalls.MomentOfTheFiller}}",
                  "runs": [{ "text": "Changed ", "bold": false }, { "text": "it", "bold": true }]
                }
                """);
        after.Length.ShouldBe(expected: 2);
        after[0].ToJsonString().ShouldBe(expected: edited.Body.ToJsonString());
        after[1].ToJsonString().ShouldBe(expected: before[1].ToJsonString());
    }

    /// <summary>
    /// An edit with runs that are cut in another way but look the same as the stored text answers 200 with the same
    /// version, and stores and records nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutBullet_TextThatLooksTheSame_KeepsTheVersion()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await PutAsync(
                client: client,
                id: filled.BulletIds[0],
                version: 1,
                runs:
                [
                    LibraryCalls.Run(text: "  Built"),
                    LibraryCalls.Run(text: "\n\"it\" with "),
                    LibraryCalls.Run(text: "Jo", bold: true, link: "https://example.test/it"),
                    LibraryCalls.Run(text: "s\u00E9", bold: true, link: "https://example.test/it"),
                    LibraryCalls.Run(text: " "),
                ]);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        answer.Body["version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 1);
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// Of two edits that saw the same version the first one holds. The second answers 409 with the code
    /// <c>ItemChanged</c>, and its text is in no row of the library.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutBullet_SecondEditWithTheSameVersion_Answers409AndKeepsTheFirst()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.BulletIds[0];

        LibraryAnswer first = await PutAsync(
                client: client,
                id: id,
                version: 1,
                runs: [LibraryCalls.Run(text: "Typed in tab one")]);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);
        LibraryAnswer second = await PutAsync(
                client: client,
                id: id,
                version: 1,
                runs: [LibraryCalls.Run(text: "Typed in tab two")]);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: first.Text);
        second.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        IReadOnlyList<string> after = await ReadRowsAsync(factory: factory, filled: filled);
        after.ShouldBe(expected: before);
        after.ShouldContain(elementPredicate: row => row.Contains(
                value: "Typed in tab one",
                comparisonType: StringComparison.Ordinal));
        (await ReadBulletsAsync(client: client))[0].ToJsonString().ShouldBe(expected: first.Body.ToJsonString());
    }

    /// <summary>
    /// A deletion answers 204 and takes the bullet out of the library, as one change set with one entry. An edit and a
    /// second deletion then answer 404, as for a bullet that never was.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteBullet_SeenVersion_TakesItOutOfTheLibrary()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer deleted = await DeleteAsync(client: client, id: filled.BulletIds[0], version: 1);
        IReadOnlyList<string> after = await ReadRowsAsync(factory: factory, filled: filled);
        LibraryAnswer again = await DeleteAsync(client: client, id: filled.BulletIds[0], version: 1);
        LibraryAnswer edited = await PutAsync(
                client: client,
                id: filled.BulletIds[0],
                version: 1,
                runs: [LibraryCalls.Run(text: "Changed it")]);

        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
        deleted.IsNoStore.ShouldBeTrue();
        deleted.Text.ShouldBeEmpty();
        IdsOf(items: await ReadBulletsAsync(client: client)).ShouldBe(expected: [filled.BulletIds[1]]);
        foreach ((string table, int more) in ((string, int)[])
                [("library_item", 0), ("change_set", 1), ("change_entry", 1)])
        {
            StoredLibraryRows.CountOf(rows: after, table: table).ShouldBe(
                    expected: StoredLibraryRows.CountOf(rows: before, table: table) + more,
                    customMessage: table);
        }

        again.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        edited.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: after);
    }

    /// <summary>
    /// A deletion uses the version that it names: another one than the stored one answers 409 with the code
    /// <c>ItemChanged</c> and deletes nothing, and the stored version then deletes the bullet.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteBullet_OlderVersion_Answers409()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.BulletIds[0];
        await PutAsync(client: client, id: id, version: 1, runs: [LibraryCalls.Run(text: "Changed it")]);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer older = await DeleteAsync(client: client, id: id, version: 1);
        LibraryAnswer newer = await DeleteAsync(client: client, id: id, version: 3);
        IReadOnlyList<string> after = await ReadRowsAsync(factory: factory, filled: filled);
        LibraryAnswer deleted = await DeleteAsync(client: client, id: id, version: 2);

        older.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        newer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        after.ShouldBe(expected: before);
        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
    }

    private const string Email = "ada.lovelace@example.test";

    /// <summary>A sign that takes three bytes as UTF-8, the most of all signs for one UTF-16 character.</summary>
    private const char WideSign = '\u8A9E';

    private static readonly DateTimeOffset _deletedAt = new(
            year: 2027,
            month: 1,
            day: 3,
            hour: 3,
            minute: 4,
            second: 5,
            offset: TimeSpan.Zero);

    private static readonly JsonSerializerOptions _unescaped = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static Task<LibraryFiller.Filled> SignInAsync(ResumeApiFactory factory, HttpClient client)
    {
        return LibraryFiller.SignInWithALibraryAsync(factory: factory, client: client, email: Email);
    }

    private static Task<IReadOnlyList<string>> ReadRowsAsync(ResumeApiFactory factory, LibraryFiller.Filled filled)
    {
        return StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);
    }

    /// <summary>
    /// Sends a text to the route that adds a bullet and to the one that edits it, and expects that no row of the
    /// library is changed.
    /// </summary>
    private static async Task<IReadOnlyList<LibraryAnswer>> ShouldStoreNothingAsync(string members)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer added = await LibraryCalls.SendTextAsync(
                client: client,
                method: HttpMethod.Post,
                address: LibraryCalls.BulletsOf(roleId: filled.RoleIds[0]),
                json: $"{{{members}}}");
        LibraryAnswer edited = await LibraryCalls.SendTextAsync(
                client: client,
                method: HttpMethod.Put,
                address: LibraryCalls.AddressOf(list: LibraryCalls.Bullets, id: filled.BulletIds[0]),
                json: $"{{\"version\":1{(members.Length == 0 ? string.Empty : ",")}{members}}}");

        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
        return [added, edited];
    }

    private static Task<LibraryAnswer> PostAsync(HttpClient client, Guid roleId, JsonObject[] runs)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: LibraryCalls.BulletsOf(roleId: roleId),
                body: LibraryCalls.AddBulletBody(runs: Copied(runs: runs)));
    }

    private static Task<LibraryAnswer> PutAsync(HttpClient client, Guid id, int version, JsonObject[] runs)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: LibraryCalls.AddressOf(list: LibraryCalls.Bullets, id: id),
                body: LibraryCalls.EditBulletBody(version: version, runs: Copied(runs: runs)));
    }

    private static Task<LibraryAnswer> DeleteAsync(HttpClient client, Guid id, int version)
    {
        return LibraryCalls.DeleteAsync(client: client, list: LibraryCalls.Bullets, id: id, version: version);
    }

    /// <summary>Copies runs, because a JSON node can stand in one body only and a test sends its runs twice.</summary>
    private static JsonObject[] Copied(JsonObject[] runs)
    {
        return [.. runs.Select(selector: run => run.DeepClone().AsObject())];
    }

    /// <summary>Reads the bullets of the first role of the first job.</summary>
    private static async Task<JsonObject[]> ReadBulletsAsync(HttpClient client)
    {
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);
        JsonNode job = library.Body["jobs"].ShouldNotBeNull()[0].ShouldNotBeNull();
        JsonNode role = job["roles"].ShouldNotBeNull()[0].ShouldNotBeNull();
        return
        [
            .. role["bullets"].ShouldNotBeNull().AsArray()
                    .Select(selector: bullet => bullet.ShouldNotBeNull().AsObject()),
        ];
    }

    private static Guid[] IdsOf(JsonObject[] items)
    {
        return [.. items.Select(selector: item => item["id"].ShouldNotBeNull().GetValue<Guid>())];
    }

    private static JsonArray RunsOf(JsonObject bullet)
    {
        return bullet["runs"].ShouldNotBeNull().AsArray();
    }

    private static void ShouldHoldRuns(LibraryAnswer answer, JsonObject[] expected)
    {
        RunsOf(bullet: answer.Body).ToJsonString().ShouldBe(
                expected: new JsonArray(items: [.. Copied(runs: expected)]).ToJsonString());
    }

    /// <summary>Makes runs of wide signs of which every second one is bold, so no two neighbours are joined.</summary>
    private static JsonObject[] AlternatingRuns(int count, int length)
    {
        return
        [
            .. Enumerable.Range(start: 0, count: count).Select(selector: index => LibraryCalls.Run(
                    text: new string(c: WideSign, count: length),
                    bold: index % 2 == 1)),
        ];
    }

    private static string AddressOf(int length, char filler = 'a')
    {
        return "https://example.test/".PadRight(totalWidth: length, paddingChar: filler);
    }

    /// <summary>Reads the addresses that a test of the rule for a link address has as its rows.</summary>
    private static string[] AddressesOf(string test)
    {
        return
        [
            .. typeof(LinkAddressTests).GetMethod(name: test).ShouldNotBeNull()
                    .GetCustomAttributes<InlineDataAttribute>()
                    .Select(selector: row => row.Data.ShouldHaveSingleItem().ShouldBeOfType<string>()),
        ];
    }
}
