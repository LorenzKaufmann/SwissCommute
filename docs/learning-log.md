# Learning log – SwissCommute

I build this project in pair-programming style with an AI assistant: I write the code,
the assistant explains and reviews. After every step I answer interview-style questions.
This log records my answers, an honest assessment and what I still need to work on.

Not being perfect – getting better.

## 2026-10-31 – Step 0: Working mode & Git workflow

### Questions & my answers
**Q: Why use a feature branch even for a small change when working alone?**
My answer: Separates tasks cleanly; mistakes can be fixed on the branch without affecting master ("encapsulated development").
Assessment: ✅ Core idea correct.
To add next time:
- The PR is a quality checkpoint (later: CI runs build + tests on every PR).
- master stays deployable (we will deploy from master to Azure).
- A branch can simply be thrown away.

### Learned by doing
- Before committing, check `git status`; stage specific files (`git add <file>`) instead of everything.
  (connection.json almost ended up in the docs commit.)
- Conventional Commits: lowercase description, and it must describe the *whole* change.
- `git commit --amend` creates a *new* commit (new hash), so a push needs `--force-with-lease`.
  OK on your own unmerged branch, never on master or someone else's branch.
- Files should end with a newline, otherwise the last line shows up in every future diff.
- Squash and merge → one clean commit per feature on master.

### Open / to practise
- Delete the branch after merging (forgotten once).

### Target knowledge level (Git)
Explain the feature-branch + PR workflow and why it matters, and do amend / force-with-lease safely.
Status: 🟢 mostly there

## 2026-10-31 – Step 1: Exploring the transport API

### Questions & my answers
**Q: Two files in one commit – does that contradict "one concept per commit"?**
My answer: No. A concept can span several files and still be one coherent change.
Assessment: ✅ Correct.
To add next time:
- The term is "atomic commit": one logical change, complete, nothing more.
- Rule of thumb: "Would I revert these changes together?" If yes, one commit.

**Q: Why is `feature/transport-client` a good branch name?**
(Note: the navigator gave the name away before I could answer, so I explained it afterwards.)
My answer: The prefix names the category of change; the rest says precisely what is built.
Assessment: ✅ Correct.
To add next time:
- Prefixes match Conventional Commit types; tools group branches by prefix and can attach rules to them.
- Name the result ("transport-client"), not the activity ("api-exploration").

**Q: What does the API return, and how do delay and times look?**
My answers: /locations returns a list of stations (id, name, coordinate, ...). `delay` is on `from`/`to`, 0 probably means on time.
Times look like `2026-10-31T13:08:00+0100`. `departure` is the plan, `prognosis.departure` the real-time forecast.
Assessment: ✅ All correct, and I stayed careful ("probably") where one sample was not enough.
To add next time:
- Station ids are strings, not numbers (important for DTOs).
- `delay` is in minutes; 0 = on time, null = no real-time data. Our logic must distinguish these.
- `+0100` is a UTC offset, not a time zone. The time zone is Europe/Zurich (+0100 in winter, +0200 in summer).
- `prognosis` also contains platform changes (possible future feature).

**Q: How does the API's time format differ from ISO 8601?**
My answer: ISO uses `+01:00`, the API sends `+0100` – the colon is missing.
Assessment: ✅ Correct.
To add next time: ISO 8601 has a basic format (no separators) and an extended format (with separators). The API mixes both, so strict parsers may reject it. We will verify this with a test.

**Q: What does a `+` mean in a URL query string?**
My answer: It separates the date from the summer/winter time information.
Assessment: 🟡 That describes the timestamp, not the URL.
Correct answer: In a query string, `+` means a space. The server silently receives `13:08:00 0100`. A literal plus must be encoded as `%2B`.
Lesson: Encode every value that goes into a URL, not only the ones with umlauts.

### Discovered myself
- Station names are ambiguous (Pfäffikon SZ / ZH), and the API picks a match by fuzzy search, even for a typo ("Pfïffikon").
  → Store the official station id (e.g. 8503209), not the name. Search by name, work with ids.
- /locations is a text search that returns ranked candidates; ids do not match there. /connections accepts names or ids.

### Learned by doing
- URL encoding: characters become UTF-8 bytes written as `%XX` (ä = `%C3%A4`, space = `%20`).
- `.http` files: variables (`@name`, `{{name}}`), `###` separators with request names, `Accept` header.
- First push of a new branch: `git push -u origin <branch>`.
- With squash merge, fix-up commits are fine; the final message can be edited when merging.
- Conventional Commit type is `feat`, the branch prefix is `feature/`.

### Open / to practise
- After a fix, verify the *result* (the response), not just the code. The direction was wrong twice.
- Commit messages in imperative mood ("add", "correct"), not past tense ("corrected").

### Target knowledge level
- HTTP & URL encoding: explain percent-encoding, reserved characters (`&`, `=`, `+`) and why every value must be encoded. Status: 🟡
- Dates & times: explain UTC offset vs time zone, ISO 8601, and why `DateTimeOffset` matters. Status: 🟡
- API exploration: explain why you explore an API before writing DTOs, and why we store ids. Status: 🟢

## 2026-10-31 – Step 2: DTOs for the transport API

### Questions & my answers
**Q: What do we build in this step, and why do DTOs live in Infrastructure?**
My answer: C# types that hold the data from the external API. If the API changes, only Infrastructure changes, not the Core logic – this limits the impact of an API change.
Assessment: ✅ Correct.
To add next time: Term "anti-corruption layer"; in English the impact of a change is called its "blast radius".

**Q: Why `record`?**
My answer: To recognise which files contain DTOs; value equality.
Assessment: 🟡 Value equality is right; recognising DTOs is not the reason (folder and name do that).
Correct reasons: immutability (with `init`), value equality, little code.

**Q: Which types for id, delay and times?**
My answers: `id` as `string?`, `delay` as `int?` (null = no data, 0 = on time), `DateTimeOffset?` for times.
Assessment: ✅ Types correct; 🟡 reasoning for `string`.
To add next time:
- `id` is a string because the JSON sends it in quotes; ids are identifiers, not numbers (like postcodes).
- Rule of thumb: quotes in JSON → `string`, no quotes → number.

**Q: Attribute per field (A) or JsonSerializerDefaults.Web (B)?**
My answer: A – nothing happens invisibly, so someone new to the code finds their way.
Assessment: ✅ Good reasoning. Bonus: C# properties can be renamed without breaking the mapping.

**Q: Why `LocationsResponse` and not `LocationsDto`?** (my own question)
Answer I got: `…Response` = the envelope a whole endpoint returns; `…Dto` = data objects inside it.
`ConnectionDto` vs `ConnectionsDto` would differ by a single "s".

### Learned by doing
- Map JSON systematically, from the outside in: every `{ }` → a record, every `[ ]` → `IReadOnlyList<T>`.
- DTOs mirror only the JSON. `Route` is our own domain concept and does not belong there.
- YAGNI: only map what we need. The top-level `stations` is an object, not a list. Mapping it as a list would have crashed.
- `?` on the list (`IReadOnlyList<string>?`), not on the items, when only the list can be missing.
- Never return `null` for collections → default to an empty list (`= []`).
- Record body `{ … }` with fields without a modifier = **private fields**; System.Text.Json ignores them → every value stays null, silently.
- `[property: …]` is only needed for positional records; on normal properties it is redundant.
- `{ get; set; }` makes a record mutable; `{ get; init; }` only allows setting during creation.
- Positional vs nominal records: nominal with `init` is more readable when there are many attributes.
- File-scoped namespaces; `ImplicitUsings` makes `using System;` etc. unnecessary.

### Open / to practise
- **A green build does not mean "all good" – read the warnings.** (CS0657 / CS0649 pointed to the private-field bug.)
- *Departure* vs *destination*: mixed up twice. A checkpoint has arrival/departure; the destination is where a connection ends.
- Plural of abbreviations without an apostrophe: "dtos", not "dto's".

### Target knowledge level
- Records & immutability: explain record vs class, `init` vs `set`, positional vs nominal. Status: 🟡
- JSON mapping: map a JSON structure to C# types and justify nullability. Status: 🟢
- Compiler warnings: read and understand them, know `TreatWarningsAsErrors`. Status: 🟡

## 2026-11-01 – Step 3: Typed client with SearchStationsAsync + first tests

### Warm-up (repetition of open points)
**Q: Serialize vs deserialize – which one do we do with the API response?**
My answer: Serialize = object → JSON, deserialize = JSON → object. We deserialize.
Assessment: ✅ Correct. (Works for any object and any format, not only DTOs and JSON.)

**Q: What is wrong with `{ get; set; }` on a record, and how do you fix it?**
My answer: A public setter lets anyone change the DTO; use `init` so the value can only be set once.
Assessment: ✅ Correct. Status for records & immutability: 🟡 → 🟢

### Questions & my answers
**Q (my own): Why should DTOs be immutable?**
Answer I got: A DTO is a snapshot of external data. Immutability lets the compiler prevent accidental changes
(e.g. someone turning a `null` delay into `0`), makes objects thread-safe and keeps value equality/hash codes reliable.
Changes via `with` create a copy.

**Q (my own): What does `sealed` mean?**
Answer I got: No class can inherit from it. "Design for inheritance or prohibit it." Makes intent explicit,
prevents unexpected overrides, small JIT optimisations. Replaceability comes from interfaces, not inheritance.

**Q: Why not `new HttpClient()` everywhere, and what does IHttpClientFactory do better?**
My answer: The factory manages connections, pools them and refreshes them for DNS changes. New clients use up ports;
a static client never notices DNS changes.
Assessment: ✅ Correct.
To add next time:
- Ports run out even if every HttpClient is disposed correctly: closed connections stay in TIME_WAIT.
- The factory pools the HttpMessageHandlers (the real connections), not the HttpClient instances.
- Typed client: our class receives an `HttpClient` in the constructor, not the factory itself.

**Q: How do you test an HTTP client without the network?**
My answer: A fake handler in the HttpClient returns recorded real responses; the client cannot tell the difference.
Assessment: ✅ Correct.
To add next time: The class is `HttpMessageHandler`. The fake also records the request (`LastRequest`), so we can verify the URL the client built.

**Q: Tell me about a bug your tests found.**
My answer: The BaseAddress `…/v1` without a trailing slash made the request go to `/locations` instead of `/v1/locations`.
Assessment: 🟡 Good story, cause slightly off.
To add next time:
- The Uri keeps `…/v1`; the problem is resolving the relative URL against it (RFC 3986): the last segment is treated like a file and replaced.
- Rule: BaseAddress ends with `/`, relative URL starts without `/`.
- Tell it as: what happened → cause → fix → prevention (validate configuration at startup, "fail fast").

### Learned by doing
- `GetFromJsonAsync<T>` is an extension method from `System.Net.Http.Json`: GET + status check + deserialize.
- Deserialize into the envelope (`LocationsResponse`) but return only the list – callers should not know the API's packaging.
- `response?.Stations ?? []`: null-conditional + null-coalescing; never return null for collections.
- `ArgumentException.ThrowIfNullOrWhiteSpace` (guard clause); `Uri.EscapeDataString` for every URL value.
- An `async` method returns `Task`/`Task<T>`; with `Task<T>` you return the value, the compiler builds the task.
- Primary constructors are short, but their parameters are not `readonly` (trade-off vs readonly fields).
- `Path` is a static class; `Path.Combine` returns a string. Use `AppContext.BaseDirectory` to find test data.
- Test data: `<None Update="TestData\**" CopyToOutputDirectory="PreserveNewest" />` copies every file automatically.
- Git detects renames (`TestDate => TestData`) and keeps the file history.
- xUnit: `[Fact]`, `async Task` tests, `Assert.Equal(expected, actual)` – expected first.
- Arrange–Act–Assert: object creation belongs to Arrange; Act ideally one line.
- DRY vs DAMP in tests: extract technical setup into helpers, keep what is checked inside the test.
- Tuples + deconstruction: `var (client, _) = await CreateClientAsync(...)`; `_` is a discard.
- Null-forgiving operator `!` is fine in tests, use sparingly in production code.
- Recorded raw responses also cover escapes (`\u00fc`, `\/`).

### Open / to practise
- Read warnings before saying "it builds" (CS8618, CS1998 showed up again).
- Run the tests before reporting – a test that never ran proves nothing.
- Names must not lie (`testDataFile` contained JSON content).
- Commit messages: "SearchStation**s**Async" – check names in messages.

### Target knowledge level
- HttpClient & IHttpClientFactory: socket exhaustion, DNS, handler pooling, typed clients. Status: 🟢
- Testing HTTP clients: stub HttpMessageHandler, recorded responses, verifying requests. Status: 🟢
- URL resolution: BaseAddress trailing slash and relative URLs. Status: 🟢
- Async/await basics: Task vs Task<T>, CS1998, passing CancellationToken. Status: 🟡
- Test design: AAA, DRY vs DAMP, helpers, expected-first. Status: 🟡

## 2026-11-08 – Step 4: GetConnectionsAsync, timestamp converter and time zones

### Warm-up (repetition of open points)
**Q: Why must every value in a URL be encoded?**
First answer: Otherwise stations are not found; umlauts become "random values".
Assessment: 🟡 → after two rounds 🟢
Final answer: Characters like `&`, `=`, `+`, `#` have special meaning. Without encoding, input changes the
structure of the request: normal users get wrong results, attackers can inject parameters. Use `Uri.EscapeDataString` for every value.

**Q: Time zone vs UTC offset, and why DateTimeOffset?**
First answer: Mixed up time zone and offset; DateTimeOffset because it can read "+0100".
Assessment: 🟡 → after several rounds 🟢
Final answer: An offset is only the difference to UTC at a moment; it says nothing about a region (+01:00 fits Zurich, Paris, Lagos).
A time zone (Europe/Zurich) is a region with rules for which offset applies when (DST). DateTimeOffset stores the offset, so the
instant is unambiguous on every server. `DateTime` with `Local` uses the server's zone – in the cloud usually UTC –
so a 06:42 notification would only be sent at 07:42 Swiss time (2 hours late in summer), and only in production.
Note: DateTimeOffset stores an offset, not a time zone. For recurring times ("every day at 07:12") we need TimeZoneInfo.

**Q: Your build is green – is your code fine?**
Assessment: 🟡 → 🟢
Final answer: Green build = no compiler errors. Warnings showed my DTOs had fields instead of properties (all values would be null).
Green tests only prove what they check: my first client test was green with a wrong BaseAddress; only a test on the request URL found it.

### Thinking aloud before coding (new working rule)
My first attempt for GetConnectionsAsync: input (station ids, time, token), output (list, empty if none),
edge cases (encoding, server errors), approach (URL, deserialize, return).
To add next time:
- CancellationToken is for aborting a running operation (timeout, client disconnects), not for invalid input.
- `DateTimeOffset` is a value type and can never be null – no null check needed.
- Server errors are not the client's job to show to users: the client throws, the caller decides (separation of concerns).
- The URL has no offset: the API assumes Swiss local time → convert before formatting.

### Questions & my answers
**Q: An external API returns timestamps your deserializer does not understand. What do you do?**
My answer: Create a class deriving from `JsonConverter<DateTimeOffset>` and adapt `Read`.
Assessment: 🟡 Right solution, but the path to it is what counts.
To add next time: Tell it as diagnosis (test + JsonException path) → alternatives (string property, timestamp, options) →
decision → safeguard (test with recorded response). `Write` is abstract and must be implemented.

**Q: What is TDD, and did it help you?**
My answer: Write the test first, empty method, test is red, then implement until green.
Assessment: 🟡 Mechanics right.
To add next time: Red → Green → **Refactor**. Concrete benefit: the test exposed the `+0100` problem before the code ever ran against the real API.
Starting red proves the test can fail at all.

**Q: How do you know your tests would actually find bugs?**
My answer: I break the code on purpose; without the time zone conversion all three theory cases failed.
Assessment: ✅ Correct, with a real example.
To add next time: The term is mutation testing (tool: Stryker.NET). Choose inputs where wrong code gives a different result (UTC, not Swiss time).

### Learned by doing
- TDD cycle: `throw new NotImplementedException()` → red → implement → green.
- `JsonConverter<T>`: override `Read` (and the abstract `Write`); register via `[JsonConverter(typeof(...))]`.
  A converter for `DateTimeOffset` also handles `DateTimeOffset?`.
- `DateTimeOffset.TryParse` is more tolerant than System.Text.Json; use `CultureInfo.InvariantCulture` for parsing too.
  Rule: data between machines → invariant culture; display for humans → user culture.
- `TimeZoneInfo.ConvertTime(dateTimeOffset, zone)` always works – the overloads with a source zone exist for `DateTime`, which has no offset.
- Daylight saving time depends on the date, not on the offset you pass in (my "summer" case first used a November date).
- Format `HH` (24h) vs `hh` (12h); `TimeSpan` does not support `HH`.
- xUnit `[Theory]` + `[InlineData]`; attribute arguments must be constants → pass strings and parse.
- Expected values in tests should be literal; computing them with production code (`Uri.EscapeDataString`) mirrors the implementation.
- Order asserts so the first failure shows the cause (count before `First()`).
- `Assert.Equal` on DateTimeOffset compares the instant, not the offset → assert `.Offset` separately if it matters.
- `IReadOnlyList` (ordered, indexer) vs `IReadOnlyCollection` (count + enumeration).
- DTO properties stay nullable (external data can be missing); our own method parameters can be non-nullable (we decide).
- A guard clause that can never fail is misleading dead code.
- "Make invalid states unrepresentable": let the type guarantee what a check would enforce.
- `git merge master` into a feature branch vs `git rebase master` (rewrites history, needs force push).
- The API returns the next connections from the requested time (07:12 → first train 07:19).

### Open / to practise
- Send the exact error message (code + text) instead of describing it; read it first.
- If the fix seems to be "convert to DateTime", stop and rethink.
- Clean up `using`s before committing (still forgotten sometimes).
- Comments in code in English.
- Interview answers: tell the story (diagnosis → options → decision → safeguard) and name what you learned.

### Target knowledge level
- Dates & times: offset vs zone, DateTimeOffset vs DateTime, conversion, DST. Status: 🟢
- URL encoding & parameter injection. Status: 🟢
- Custom JSON converters. Status: 🟢
- TDD & test quality (mutation testing, test data choice, literal expectations). Status: 🟡
- Thinking aloud before coding (questions, edge cases, approach). Status: 🟡 – keep practising

## 2026-11-14 – Step 5: Options pattern, dependency injection and startup validation

### Warm-up (repetition of open points)
**Q: What is TDD, and did it help you?**
Assessment: 🟡 → 🟢 after three rounds.
Final answer: Red → Green → Refactor: write a failing test, write as little code as possible to make it pass, then clean up.
In SwissCommute the test for GetConnectionsAsync failed with a JsonException: the API sends `+0100` instead of ISO `+01:00`.
Without the test against a recorded response this would only have shown up in production.

**Q: An external API returns timestamps your deserializer does not understand. What do you do?**
Assessment: 🟡 → 🟢 after two rounds.
Final answer: Diagnosis (test + JsonException path) → alternatives (string property: error-prone; Unix timestamp: missing for the prognosis;
custom `JsonConverter`) → decision (converter: clean DTOs, one place) → safeguard (ADR + test with a recorded real response). About one minute.

### Concepts I asked to have explained (my own questions)
- **Dependency injection:** a class receives its dependencies instead of creating them. The constructor honestly shows what it needs.
  Not to be confused with a service locator (asking a service for dependencies) – an anti-pattern.
- **DI container:** registers "recipes" at startup and resolves (builds) objects later; also manages their lifetime.
- **Registering:** adding a recipe, e.g. how to build a `TransportApiClient` including its `HttpClient`.
- **IHttpClientFactory:** builds HttpClients in the background and manages the handlers (pooling, DNS refresh). We never call it ourselves.
- `AddInfrastructure` is an extension method on `IServiceCollection` (the container), not on `IHttpClientFactory`.

### Thinking aloud before coding
First idea: an own `IHttpClientService` that creates HttpClients.
Assessment: 🔴 Reinventing `IHttpClientFactory`. Right instinct: Program.cs should not know the details → extension method `AddInfrastructure()`.
Good: name config by purpose (`TransportApi`, not `httpClientConfig`), validate at startup instead of first request.

### Questions & my answers
**Q: What is dependency injection, and why do you use it?**
Assessment: 🟡 → 🟢
Final answer: A class gets its dependencies from outside. Main benefit: testability – the transport client receives an HttpClient,
in tests one with a fake HttpMessageHandler, no network. Plus loose coupling: implementations can be swapped via interfaces.

**Q: How do you make sure your app never runs with a wrong configuration?**
Assessment: 🟡 → 🟢
Final answer: Options class with DataAnnotations (`[Required]`, `[Url]`, `[Range]`), a custom rule (BaseUrl ends with `/`) and
`ValidateOnStart()` – the app refuses to start and names the wrong value. Tests verify the validation itself.
Story: a config key named differently from the property → timeout would silently have been 0; validation caught it at startup.

**Q: Your properties are non-nullable. Can they still contain null?**
Assessment: 🔴 → 🟢
First answer mixed things up ("string inherits from object, int does not" – int inherits from object too).
Final answer: Reference types can be null, value types cannot. `string` vs `string?` (C# 8 nullable reference types) is only a compiler check.
Tools that set values via reflection (configuration binder, JSON deserializer) can still write null. My test with `"BaseUrl": null`
crashed with a NullReferenceException inside the validation rule → data from outside must be checked despite the annotations.

### Learned by doing
- Options class: `public const string SectionName`, `init` properties, `string.Empty` instead of a real default (fail fast), no `[Required]` on `int`.
- `[Required]` cannot detect a missing `int` (it is 0, never null) – `[Range(1, 120)]` catches it.
- Units belong in names: `TimeoutSeconds`. Config keys must match property names exactly.
- `AddOptions<T>().Bind(...).ValidateDataAnnotations().Validate(..., message).ValidateOnStart()`.
- Options are registered as `IOptions<T>`, not `T` – asking for `T` compiles but fails at runtime.
- The `AddHttpClient<T>((serviceProvider, client) => ...)` lambda runs later, every time an HttpClient is built.
- Error messages should name the full config path (`TransportApi:BaseUrl ...`).
- `EndsWith('/')` (char, exact) instead of `EndsWith("/")` (culture-sensitive string comparison).
- `x?.Method() == true` turns a `bool?` into a `bool`; `cond ? false : x` can always be written shorter.
- Binding surprises: a key with value `null` sets the property to null; `""` or `"1.5"` for an `int` fails at binding (InvalidOperationException), before validation.
- Tests: in-memory configuration (`AddInMemoryCollection`), real `ServiceCollection`, `.Value` triggers validation (ValidateOnStart only runs in a real host).
- `Assert.Throws<T>` + `Assert.Contains` with the exact message part; one cause per test case; group tests by behaviour, not by input.
- Boundary value analysis: test 0 and 121 for a range of 1–120.
- Typed clients are registered under their type name: `CreateClient(nameof(TransportApiClient))`.
- Mutation test: re-inserting the `GetRequiredService<TransportApiOptions>` bug made exactly the happy-path test fail.
- Reading stack traces from bottom to top.

### Git
- A branch was created from the feature branch instead of master → `git rebase --onto master feature/transport-client` moved only my two commits.
- Rebase creates new commits (new hashes) → `push --force-with-lease`.
- `git add -p` to split changes in one file into two commits; check with `git diff --staged`.
- Merge methods: merge commit / squash / rebase. Squash for work-in-progress commits, rebase when every commit stands on its own.
  GitHub remembers the last method and suggests the branch name as message – check both before clicking.
- Never rewrite master's history once published.
- `git merge master` into the feature branch so CLAUDE.md changes reach new sessions on that branch.

### Open / to practise
- Check `git status` (current branch) before `git switch -c`.
- Check the merge method and the commit message before merging a PR.
- In interview answers: always end with the lesson ("therefore I …").

### Target knowledge level
- Dependency injection & DI container: Status 🟢
- Options pattern & startup validation: Status 🟢
- Nullable reference types vs reference/value types: Status 🟢
- Git: rebase --onto, add -p, merge methods: Status 🟡
- TDD (repetition): Status 🟢

## 2026-11-15 – Step 6: Pull request for the transport client

### Learned by doing
- PR description structure: Summary, Changes, Design decisions, Notable findings, How to test, Next steps.
- "How to test" = instructions for a reviewer: commands plus expected result.
- Never link to branches that will be deleted (link to master).
- Markdown pitfalls: a leading tab turns a list into a code block; lines without a blank line or bullet merge into one paragraph.
- Squash merge for work-in-progress commits; the commit message describes the change, not "merge of branch X".
- Commit bodies are plain text (no backticks), lines under ~72 characters.

## 2026-11-15 – Algorithm exercise: next departure (interview mode)

### Assessment
Strong: clarifying questions before coding (sorted? equal time? no departure left? invalid time?), own examples incl. edge cases,
found five bugs by tracing (wrong boundary check, > instead of >=, index out of range, wrong midpoint, endless loop).
To practise: complexity order (confused O(n log n) with binary search), empty input as a standard edge case,
trace values from the current code (not from memory), C# syntax on the whiteboard (.Count vs .Length).

### Learned
- Lower bound: "first element >= x" – remember the candidate and keep searching left, otherwise go right.
- mid = low + (high - low) / 2 avoids integer overflow; shrink the range in both branches (mid - 1 / mid + 1).
- Pure functions: pass the list as a parameter instead of reading a field.

## 2026-11-16 / 11-21 / 11-22 – Repetition rounds

| Topic | Before | After |
|---|---|---|
| Complexity order O(1) < O(log n) < O(n) < O(n log n) < O(n²) | 🔴 | 🟢 |
| Examples for each complexity | – | 🟡 Bubble sort is O(n²); n is the variable input size, a constant length is O(1) |
| Why binary search is O(log n) (~20 steps for 1 million) | – | 🟢 |
| Lower bound | 🟡 | 🟢 |
| TimeSpan (duration) vs DateTimeOffset (point in time) vs TimeOnly (time of day) | 🔴 | 🟢 |
| Core vs Infrastructure / Dependency Inversion Principle (the D in SOLID) | 🔴 | 🟢 |
| Positional vs nominal records (constructor enforces all values; `required`) | – | 🟢 |
| Lifted operators: DateTimeOffset + TimeSpan? → DateTimeOffset? | – | 🟢 |
| Merge methods: squash for work steps, rebase for clean standalone commits | 🟡 | 🟢 |

## 2026-11-22 – Step 7: Domain models, mapping and the anti-corruption layer

### Questions & my answers
**Q: What is an anti-corruption layer, and how did you implement it?**
First answer: confused it with the `internal` visibility.
Assessment: 🟡 → 🟢 after several rounds.
Final answer: A translation layer between the external API and Core that protects Core from API changes and quirks.
DTOs mirror the API, the JSON deserializer (with a custom converter for "+0100") reads into them, the mapper translates
them into Core's own domain models. `internal` + `InternalsVisibleTo` let the compiler enforce that nobody bypasses it.

**Q: An API returns an incomplete entry in a list. What do you do?**
Assessment: 🟢
Final answer: Skip and log instead of an exception (otherwise all valid entries are lost); no default values (they would
lie); structured logging so it is not silent; tested with the invalid entry in the middle – a mutation test (break instead
of continue) showed that an invalid entry at the end would not have caught the bug.

**Q: Why are DTOs and the client internal, and how do you test them?**
Assessment: 🟡 → 🟢
Final answer: Otherwise the API or the Azure Function could bypass the layer; callers only get `ITransportClient`.
Tests see internals via `InternalsVisibleTo`.

### Discovered myself
- The transport API only answers within a timetable window (~10 days back, ~5 months ahead, in UTC); outside → HTTP 400.
  The error shows the time in UTC, which confirms the API interprets our time as Swiss local time. Tracked as a GitHub issue.
- Future connections come with `"delay": null` – confirms null = no real-time data.

### Learned by doing
- Domain models belong to Core; Infrastructure only fills them (otherwise circular dependency).
- Positional records: the parameters ARE the properties (PascalCase, no redeclaration).
- Computed property `ExpectedDeparture => PlannedDeparture + Delay` – single source of truth.
- Don't model states we can't detect yet (cancellation: verify against a real response first).
- Interface members have no `public`/`async`; `async` is an implementation detail.
- Mapper as a static class (single responsibility, pure, testable); nullable return instead of the Try pattern;
  a `Try…` prefix promises `bool` + `out`.
- `is int minutes ? … : null`, list pattern `is [var line, ..]`, analyzer hints (CA1826) are suggestions to understand, not to obey blindly.
- C# cannot overload by return type only.
- `ILogger<T>` (not `ILogger`) – same pattern as `IOptions<T>`; structured logging with placeholders, not interpolation.
- `AddHttpClient<ITransportClient, TransportApiClient>` registers the HttpClient under the interface name.
- `AddHttpClient` already registers logging; libraries use logging, the application configures it.
- Inconsistent accessibility (CS0050/CS0051): public members cannot expose internal types → cascade to internal.
- An internal test method is silently ignored by xUnit – always check the test count.
- `[MemberData]` must be public; xUnit1045 (non-serializable data) → select cases by name with a switch expression.
- Test data: named values shared by helper and asserts; decoys (different values) catch wrong mapping paths;
  equivalence classes instead of all combinations; `with` for "valid object minus one field".
- `Assert.Single` returns the element; `Assert.Equal(["S1", "S2"], connections.Select(…))`.
- Every commit should build and pass (git bisect); `refactor:` when behaviour does not change.
- Effective accessibility is the narrowest on the way: a public method in an internal class is internal.

### Open / to practise
- Check `git status` / `git diff --staged` before committing (an unrelated .http change slipped in once).
- Name things precisely in interviews (`InternalsVisibleTo`, "abgewandelte Kopien" instead of "Mutationen").

### Target knowledge level
- Anti-corruption layer & domain modelling: 🟢
- Mapping, nullability and defensive handling of external data: 🟢
- Logging (structured, ILogger<T>): 🟡
- xUnit advanced (Theory, MemberData, serialization, discovery): 🟢
- Visibility (internal, InternalsVisibleTo, accessibility rules): 🟢

## 2026-11-29 – Step 8a: Delay status evaluation

**Topics:** TDD (Red → Green → Refactor), equivalence classes, boundary values, triangulation, mutation testing, type design, enum defaults, generic constraints, ADR writing

| Question / topic | Lorenz's answer | Assessment |
|---|---|---|
| Type for a recurring departure time | First `DateTimeOffset` ("more info is better") | 🟡 A type should express exactly the meaning (`TimeOnly`); a fixed offset breaks with DST. Revisit in 8b. |
| Matching the user's connection | "Closest to the requested time" → then planned departure | 🟢 after discussion: identity = planned departure, exact match; no match is its own state (fail loudly). |
| What is an equivalence class? | Did not know → applied it correctly (null / ≤ threshold / > threshold) | 🟢 |
| `default` of an enum | "The first value" → "the value 0; the first only without explicit values" | 🟢 Secured with `Unknown = 0`. |
| Is a compile error "red"? | "Only if the test is correct and just the implementation is missing" | 🟢 |
| TDD discipline | Implemented all branches at once at first, then reverted to a minimal implementation | 🟢 Understood "only as much code as the current test needs". |
| Expected values in tests | Used `default(DelayStatus)` as expected value | 🟢 after review: expected values are explicit. |
| Why test a case that is green immediately? | Answered with the table of wrong implementations | 🟢 Each case guards against a specific wrong implementation. |
| Triangulation | Found `(10, 9)` → `(10, 10)` to catch a hard-coded threshold | 🟢 |
| Mutation check `>` → `>=` | Predicted correctly: `(5,5)` and `(10,10)` turn red | 🟢 |
| Exception type and test | `ArgumentOutOfRangeException`, `Assert.Throws`, `ParamName` | 🟢 First wanted to check `Message` (fragile, localized) → `ParamName`. |
| `ThrowIfNegative` vs `ThrowIfLessThan` for `TimeSpan` | `INumberBase<T>` not implemented, `IComparable<T>` is | 🟢 Generic constraints decide, not "simple type vs object". |
| Guard position | "First, otherwise null returns Unknown instead of throwing" | 🟢 Pinned by a test with `Delay = null`. |
| Interview: method on `Connection`? | "Data lives there; extract once the rule grows or needs dependencies" | 🟢 Term to use: Information Expert (GRASP). |
| Interview: how do you know the tests are good? | TDD, mutation testing, equivalence classes, boundaries, triangulation example | 🟢 Strong answer. |
| Interview: `TimeSpan` without default? | First "developer might not know they can pass a value" → "diverging defaults" | 🟢 after second attempt: the type carries the unit; single source of truth in configuration. |
| ADR 007 | Three iterations, from thin to complete | 🟢 Mixed up delay and threshold in the first draft; alternatives and safeguards added later. |

**Open points to revisit:** `TimeOnly` vs `DateTimeOffset` for the route (8b), C# naming conventions (PascalCase enum values, `if (` spacing → `.editorconfig`), always state *why* for each test case.

## 2026-11-29 / 12-06 – Step 8b: Route and connection matching

**Topics:** TDD test ordering, value equality of records, time zones and DST, triangulation, mutation testing, test design (one difference per test, no logic in tests), refactoring

| Question / topic | Lorenz's answer | Assessment |
|---|---|---|
| Fields of a route | First included `Delay` and arrival → only stations + departure | 🟢 Route = recurring habit, connection = concrete train today. |
| `class` with primary constructor vs `record` | Used a `class` | 🟢 after review: class parameters are not properties; records generate properties and value equality. |
| `TimeOnly` for the route | "Repeats daily; a fixed offset is wrong half the year" | 🟢 |
| Where does `Matches` live? | First `Connection` ("knows all routes") → `route.Matches(connection)` | 🟢 after review: Information Expert applied correctly the second time. |
| No match | First "the user is between stations" / "take the nearest one" → `null` = not in the response | 🟢 Normal case, no exception; never guess another train. |
| Two matches | First wanted to add the line → `FirstOrDefault` (YAGNI) | 🟢 Weighed the costs: line is nullable, can be renamed. |
| Ignoring seconds | First `IComparable` → compare `Hour` and `Minute` in `Matches` | 🟢 One place, covers both sides, no data lost. |
| Where does the Swiss time zone live? | First "in Infrastructure, accessible to Core" | 🟢 after review: Core cannot reference Infrastructure; shared code lives in Core. |
| TDD test order | Started with several `true` cases at once | 🟢 Learned: pick the next test that forces the next smallest change; `true` cases alone force nothing. |
| Logic in tests | Derived the route time from the connection in Arrange | 🟢 One difference per test, everything else from the helpers. |
| Mutation check with `LocalDateTime` | Test turned red because of an exception | 🟢 Always read the failure message; `LocalDateTime` depends on the machine. |
| Triangulation for time zones | UTC case vs summer case | 🟢 A fixed `+01:00` passes in November and fails in July. |
| ADR 008 | Several iterations; mixed up "no match" behaviour, the reason for `SwissTime` in Core and "point in time" vs "wall-clock time" at first | 🟢 Final version complete with seven decisions, alternatives and safeguards. |
| Refactoring | Removed the duplicated time zone from Infrastructure, relied on existing tests and verified them with a mutation check | 🟢 |

**Repetition (one week later):**

| Question / topic | Lorenz's answer | Assessment |
|---|---|---|
| `==` on records vs classes | "Records compare all properties, classes the reference; stations by ID because names can differ" | 🟢 (was 🔴) |
| Why convert the connection, not the route? | Needed the "station board" picture: route = habit, connection = concrete train; translate the board into the user's clock | 🟢 after a longer discussion. Key: instant → wall clock is always unique; wall clock → instant has 0 or 2 results on DST days. |
| Why two delay tests? | A: our delayed train is still ours. B: an earlier delayed train arriving at our time is not ours | 🟢 Each test catches a different mistake; one method or two is only organisation. |
| Own finding: waiting time across the DST switch | "At 01:50 in March, a train at 03:00 looks like a one-hour wait, but it is 20 minutes" | 🟢 Rule: calculate with points in time, display in local time (relevant for 8c). |

**Open points to revisit:** DST asymmetry in own words without help, "calculate with points in time, display in local time" in 8c.

## 2026-12-12 / 12-13 – Step 8c (part 1): Arrival delay and design of the alternative

**Topics:** API exploration with real data, refactoring vs feature commits, partial staging and stash, named arguments, decoys, mutation testing to find redundant tests, design of FindAlternative

**Repetition:**

| Question / topic | Lorenz's answer | Assessment |
|---|---|---|
| Conversion direction and DST, without help | "Every instant has exactly one Swiss time; the other way the conversion can fail or give two times" | 🟢 Also challenged it himself (timetables avoid 02:00–03:00, validate input) and understood: night trains run in those nights, the route is user input, the robust direction costs nothing extra. |
| Precondition of FindAlternative | "The data must fit together" | 🟡 Concrete risk: a re-polled, smaller delay makes the own train an alternative to itself. |
| `==` on `Connection` records | Answered for `Station` (name vs ID) | 🟡 For a connection the delays change over time; identity = planned departure + stations. |

**Arrival delay (12-12):**

| Question / topic | Lorenz's answer | Assessment |
|---|---|---|
| Earliest departure or earliest arrival? | Changed to earliest arrival: "the commuter has to be at work on time" | 🟢 Real data: travel times of 29 vs 43 minutes for the same route. |
| How to get the arrival delay? | Chose to extend the model correctly instead of an approximation, "for the user's trust" | 🟢 |
| API exploration | Recorded real responses himself | 🟢 Found: `delay` at a stop is the departure delay; departure +1 / arrival 0 in real data; `0` vs `null` confirmed; `realtimeAvailability` always null. |
| Rename everything named `Delay`? | First "everything that touched delay" | 🟢 after review: only the Core property; the DTO mirrors the JSON field and stays. |
| Optional or required parameter | Considered both, chose required + named arguments | 🟢 Linked to ADR 007 (silent defaults). |
| TDD step size | Implemented the full mapping at once again | 🟡 Same pattern as in 8a; compensated with mutation checks. |
| Mutation checks | Predicted 7 red tests for swapped arguments correctly | 🟢 First tried a mutation that did not compile → a mutation must compile. |
| Expected values in tests | Computed them with `AddMinutes` at first | 🟢 after review: literal values from the API prognosis. |
| Redundant test | Proved with a targeted mutation that the mapper test already covers it, then deleted it | 🟢 Evidence-based decision. |
| One commit per concern | Split refactor / test / feat; used partial staging and `git stash --keep-index` to verify the test commit builds on its own | 🟢 Staged the wrong test first. |

**Design and first tests (12-13):**

| Question / topic | Lorenz's answer | Assessment |
|---|---|---|
| Rule for the alternative | Only candidates with real-time data that arrive strictly earlier; earliest arrival wins | 🟢 Understood that "strictly earlier" excludes the own train automatically. |
| Test list | Results correct; needed help to name the wrong implementation each case catches | 🟢 Nine cases with a reason each. |
| First test | Used `TheoryData` + string switch for a single case and mixed two reasons for `null` | 🟢 after review: start with a plain `[Fact]`; one difference per test. |
| `Assert.Same` vs `Assert.Equal` | "`Equal` compares records by value, `Same` checks the object" | 🟢 |

**Open points to revisit:** TDD step size, preconditions of a method, identity of a train vs value equality of records.

## 2026-12-19 – Step 8c (part 2): FindAlternative

**Topics:** TDD rhythm, LINQ (`Where`, `MinBy`, deferred execution), lifted operators, complexity, deliberate vs accidental test coverage, ADR scope

| Question / topic | Lorenz's answer | Assessment |
|---|---|---|
| `x < y` with a `null` side | "false" | 🟢 Understood the consequence: missing real-time data is handled without extra code. |
| TDD steps | `return null` → `FirstOrDefault()` → filter with `<` → `MinBy`, each forced by a test | 🟢 Much smoother than in 8a. |
| Predictions before running tests | Correct for every step, incl. a second test turning red in a mutation | 🟢 |
| What does `MinBy` return for no match? | "An empty list" | 🟡 `Where` returns an empty sequence, `MinBy` returns `null` (for reference types; throws for value types). |
| Complexity of `Where` + `MinBy` | "O(2n)" | 🟡 Constants are dropped: O(n). Deferred execution: a single pass. `OrderBy` would be O(n log n) – answered correctly. |
| Is test 5 redundant? | "No, it shows explicitly that departure does not matter" | 🟢 Rule: a test is redundant only if another one catches the same bug on purpose, not by accident. |
| Departure vs arrival properties | Set `PlannedDeparture`/`DepartureDelay` instead of the arrival ones | 🟡 Old open point (since step 2): read the property name aloud. |
| One reason per test | Self-exclusion test first had `ArrivalDelay = null` | 🟢 after review: two reasons for `null` in one test. |
| Copied comments | Wrong comments after copying tests (twice) | 🟡 Check comments when copying. |
| Interview: one question, one answer | First answer covered all rules at once | 🟡 Answer exactly the question; keep the rest for follow-ups. Asked a clarifying question when unsure – good. |
| Interview: claims about data | "Real data confirmed trains without real-time data" | 🟡 Not observed in live responses; never claim what the data did not show. |
| ADR scope | "That is 20 decisions in one ADR again" | 🟢 Good objection: record only what a developer would ask "why?" about. ADR 010 is short and focused. |
| `git diff` before committing | A stray edit in ADR 008 had been on the remote for a week | 🟡 Found by reading the whole file; `git log -S` finds the commit that introduced a string. |

**Open points to revisit:** departure vs arrival mix-up, `Where` vs `MinBy` return values, Big-O without constants, answering exactly the question asked.
