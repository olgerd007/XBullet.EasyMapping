# Changelog

## 1.6.0 — 2026-12-27

- Add typed `IQueryable<TSource>` to `IQueryable<TTarget>` projection methods,
  including extension methods, generated nested references/collections, source
  and target paths, scalar constants, coverage, and model approvals. Inline child
  mappings into expression trees without adding EF dependencies to the library.
- Report EMAP012 for unsupported projection helpers and conversions. Verify
  navigation loading, selected columns, pagination, query counts, entity
  materialization, and cancellation through SQLite integration tests.
- Keep null-safe navigation projections narrow by guarding missing receivers
  around DTO construction and honoring non-nullable collection contracts. Verify
  tracking, filtered includes, global filters, optional-reference collection paths,
  and single/split execution of collections nested two levels deep.
- Add opt-in `ReuseTargetCollections` for existing-target updates. Clear and refill
  mutable `List<T>`, `IList<T>`, and `ICollection<T>` properties, including initialized
  getter-only collections. Replace arrays and read-only collection contracts.
- Map null collections to empty during opted-in updates, or assign null to writable
  properties with `AllowNullCollections = true`. Preserve scalar updates, explicit
  ignores, converters, and collection policies on nested updates. Creation mappings
  and default update behavior are unchanged.
- Update AutoMapper in the comparison suite to resolve two NuGet audit failures.
  Refresh the other comparison, testing, and GitHub Actions dependencies. Validate
  projections against EF Core SQLite 10.0.16 and check the attributes package
  for binary compatibility with version 1.5.0.

## 1.5.0 — 2026-11-05

- Add opt-in `AllowReferenceAssignment` to share identical reference member
  instances when no mapping or converter is declared. Preserve converter
  precedence, nullability checks, and independent supported collection containers.
- Add opt-in `NullSafeMemberMapping` to guard nested reference access and use
  default member values or empty collections for missing sources. Support
  creation, updates, constructor/init members, and collection elements while
  preserving null-aware converters. Root-source handling remains unchanged.
- Guard legacy reference intermediates without nullable annotations, including
  models imported from referenced assemblies. Their nested path results now
  propagate null. **Migration:** existing paths to non-nullable targets may report
  EMAP005; use a nullable target, supply an explicit fallback converter, or enable
  `NullSafeMemberMapping`. Explicitly non-nullable intermediates retain their
  declared behavior unless the option is enabled.
- Expand regression coverage to 616 generator tests and 94 comparison tests.
  Verify both new options through the packed consumer using neutral fixtures.

## 1.4.1 — 2026-11-03

- Accept null constants for legacy reference targets without nullable annotations,
  including properties, nested constructor parameters, and array elements. Preserve
  rejection of null constants for explicitly non-nullable targets, independently
  of the consuming project's nullable setting.
- Expand regression coverage to 552 generator tests and 94 comparison tests,
  including models imported from legacy assemblies.

## 1.4.0 — 2026-10-30

- Add a target-only `MapProperty(target, Use = nameof(Helper))` overload that
  passes the whole source to a custom helper. Support creation, updates, nested
  targets, and constructor/required-member initialization. Declare consumed source
  root properties with `Sources` to satisfy strict source coverage without ignores.
  Validate declarations and include them in model-shape approvals.
- Expand regression coverage to 536 generator tests and 94 comparison tests.

## 1.3.0 — 2026-10-30

- Select source converters explicitly with `MapProperty.Use`, including nullable
  values, nested source paths, and whole collections. Invalid helper bindings
  produce source-located configuration diagnostics.
- Supply target properties and constructor parameters with `MapConstant` and
  `MapGeneratedValue`. Generated-value helpers run once per configured target on
  each call; required-member initialization reuses the same value. Array constants
  create fresh arrays for each target and mapping call, including updates.
- Support dot-separated target paths for nested creation and existing-target
  updates, including nullable and struct intermediates. Validate conflicting,
  ignored, missing, and unwritable target paths at compile time.
- Include explicit helper names, constants, generated values, and nested target
  configurations in model-shape approvals. Existing approvals using these new
  configurations require review; builds never approve changes automatically.
- Expand regression coverage to 474 generator tests and 94 comparison tests,
  including runtime behavior, diagnostics, incremental updates, and approvals.
- Standardize handwritten C# formatting and enforce braces, multiline blocks, and
  blank-line separation in builds and CI, including standalone packaged helpers
  and test fixtures. Embedded compiler inputs and generated fixtures are exempt.

## 1.2.0 — 2026-10-29

- Support dot-separated source paths in `MapProperty` for flattening nested
  properties into target properties and constructor parameters, including updates.
  Nullable intermediate references and structs propagate null; leaf conversions
  retain the existing conversion and collection-copy rules.
- Validate each source path segment and count its root toward strict source
  coverage. Changing the configured path requires model-shape approval when enabled.
- Prefer constructors that cover non-ignored properties without public setters,
  including inherited properties and renamed source members. Keep parameterless
  construction preferred when it can cover the target.
- Attach diagnostics to the current source tree for IDE navigation, and include
  mapping names and actionable guidance in missing-source and conversion errors.
- Add regression coverage for repeated nested types, constructor selection,
  diagnostic locations, and nested source paths.
- Pin repository restores to nuget.org to avoid machine-level feed conflicts.

## 1.1.2 — 2026-10-29

- Qualify static and instance converter calls so mapping parameters cannot shadow them,
  including nullable conversions, collection elements, and existing-target updates.
- Reject file-local mapper classes with source-located EMAP001 instead of emitting
  an implementation that cannot complete the original declaration.
- Include enum underlying types in model approvals, including nested enums, so changes
  such as `int` to `long` require review even when enum values stay the same.
  Existing approvals containing enums require one reviewed refresh to add the
  `underlying` line. The v1 text format and approvals without enums are unchanged.
- Refresh the package README with published-feed installation and a complete example.

## 1.1.1 — 2026-10-28

- Remove identity LINQ projections when copying collection elements.
- Generate capacity-sized loops for converted lists from arrays and standard
  counted collection contracts, preserving nulls, converters and container isolation.
- Add collection regression tests and a frozen pre-optimization benchmark reference.
- Validate Release builds, public API approvals, and attributes package compatibility
  against published 1.1.0, with coverage gates for both production assemblies.
- Add NuGet auditing, dependency review, CodeQL, and weekly Dependabot updates.
- Retain manual shared package versioning and verify stable/pre-release tag consistency.
- Allow a longer NuGet indexing window and test recovery without republishing packages.

## 1.1.0 — 2026-10-28

- Add an owned incremental C# generator for typed DTO creation and existing-target updates.
- Support constructors, required/init members, inherited properties, nullable roots/members,
  collection materialization, declared nested mappings, and handwritten converters.
- Add strict source/target coverage and source-located compiler errors for unsupported,
  ambiguous, recursive, or unsafe mappings.
- Add opt-in model-shape approvals, automatically discovered `.mapper.approved.txt`
  baselines, and reviewable `.mapper.received.txt` candidates beside mapper sources.
- Add configurable approval locations and an optional PowerShell review helper.
- Verify 216 tests, including complex model graphs, deep-copy isolation, nullable/jagged
  collections, numeric boundaries, replacement updates, and nested approval invalidation.
- Report unsupported target indexers with EMAP009 instead of a misleading missing-source error.
- Package the generator and attributes separately with MIT licensing and repository metadata.
- Configure Windows/Ubuntu CI with documentation, package-content checks, test results,
  and verified package artifacts.

This is the first public source release of the owned generator. Earlier `0.1.0`
packages were local prototypes. Public namespace and package names remain unchanged.

EF projections, arbitrary cyclic graphs/reference tracking, presence-aware PATCH
semantics, and automatic dictionary/set/multidimensional-array mappings are outside
this release. Unsupported conversions require declared handwritten converters or
are rejected by the compiler; no runtime fallback is provided.
