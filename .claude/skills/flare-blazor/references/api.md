# Flare 0.75.0: common API

A selection from the generated reference. A component or parameter missing here may still exist; look it up as described in `SKILL.md`. Defaults are in parentheses.

Contents: [Shared](#shared-parameters) - [Layout](#layout) - [Text and buttons](#text-and-buttons) - [Fields](#fields) - [Cards, tabs, dialogs](#cards-tabs-dialogs) - [Feedback](#feedback) - [Navigation and menus](#navigation-and-menus) - [Data grid](#data-grid) - [Services](#services) - [Enums](#enums) - [Icons](#icons) - [Themes](#themes-and-palettes)

## Shared parameters

- All components: `Class`, `Style` and unmatched HTML attributes.
- Box components (`FlareStack`, `FlareCard`, `FlareGrid`, ...): `Padding`, `Margin` and their `BlockStart/BlockEnd/InlineStart/InlineEnd` variants (`FlareSpacing?`), `Width`, `Height`, `Min*`/`Max*` (CSS strings), `FillHeight`, `FlexGrow`, `FlexBasis`, `Overflow`, `Background`, `Foreground` (`FlareColor`), `Sticky`, `StickyTop`, `Relative`.
- `FlarePaper` is not a box component: it has only `Padding`, `PaddingValue` and `FillHeight` of these. `Width`, `MaxWidth` or `Margin` end up as HTML attributes without effect; use `Style`.

## Layout

- `FlareStack`: `Row` (false), `Wrap`, `Reverse`, `Gap` (`FlareSpacing.Medium`), `GapValue`, `Align` (`FlareAlignItems`), `Justify` (`FlareJustifyContent`), `StretchItems`, `StretchFirst`, `StretchLast`, `Block`
- `FlareLayoutContent`: `MaxWidth` (`ContainerMaxWidth.Full`), `Alignment`, `FillHeight`
- `FlareLayoutDrawer`: `Open`, `OpenChanged`, `Variant` (`DrawerVariant.Persistent`), `Anchor`, `Width`, `RailWidth`, `HoverExpand`, `ContentPadding`

## Text and buttons

- `FlareText`: `Typo` (`TypographyScale.BodyMedium`), `Align` (`TextAlign`), `Color`, `Weight`, `Element`, `Inherit`, `MaxLines` (0), `Mono`, `Block`, `Transform`
- `FlareButton`: `Variant`, `Color`, `Size`, `Shape`, `Disabled`, `Loading`, `LoadingText`, `LeadingIcon`, `TrailingIcon` (fragments), `Href`, `Target`, `Type` (`ButtonType.Button`), `FullWidth`, `Selected`, `Tooltip`, `AriaLabel`, `OnClick`
- `FlareIconButton`: `Icon` (`FlareIcon?`), `Variant` (`ButtonVariant.Text`), `Color`, `Size`, `Shape`, `Disabled`, `Loading`, `Selected`, `Edge`, `Href`, `Tooltip`, `AriaLabel`, `OnClick`
- `FlareSplitButton`: `ChildContent`, `MenuItems` (fragment with `FlareMenuItem`), `Variant`, `Color`, `Size`, `Disabled`, `Loading`, `FullWidth`, `Href`, `Target`, `Placement`, `MaxHeight`, `AriaLabel`, `MenuAriaLabel`, `OnClick`. Trap: with `Disabled`, a mouse click on the arrow still opens the menu. Set `Style="pointer-events: none"` while it is disabled and disable the menu items as well; see `Components/Foil/PdfButton.razor`.

Icon in a text button:

```razor
<FlareButton Variant="ButtonVariant.Tonal">
    <LeadingIcon><FlareIconView Value="FlareIcons.Add"/></LeadingIcon>
    <ChildContent>Hinzufügen</ChildContent>
</FlareButton>
```

## Fields

Common to text fields, numeric fields and selects: `Label`, `Placeholder`, `HelperText`, `ErrorText` (replaces the helper text and marks the field invalid), `Required`, `Disabled`, `ReadOnly`, `Size`, `Variant` (`InputVariant`), `For` (only for `EditContext` validation), `@bind-Value`.

- `FlareTextField`: `Immediate` (false), `DebounceInterval` (0 ms), `Clearable`, `MaxLength`, `ShowCharacterCount`, `Type` ("text"), `LeadingIcon`, `TrailingIcon`, `AdornmentStart`, `AdornmentEnd`, `Autofocus`, `FullWidth` (true), `OnKeyDown`, `OnBlur`
- `FlareNumericField<TValue>`: `Min`, `Max`, `Step` (all `double?`), `ShowStepper`, `Prefix`, `Suffix`, `Format`, `Culture`, `Immediate`, `DebounceInterval`, `Clearable`, `SelectAllOnFocus`
- `FlareSelect<TValue>`: `Items`, `ItemLabel` (`Func<TValue, string>`), `ItemDisabled`, `ItemTemplate`, `SelectedTemplate`, `GroupBy`, `Searchable`, `Fuzzy`, `NullOption`, `NoResultsText`, `Clearable`, `VirtualThreshold` (50), `VirtualMode`
- `FlareCheckbox<TValue>`, `FlareSwitch` (`bool`): `@bind-Value`, `Label`, `LabelPlacement`, `Color`, `Disabled`, `ErrorText`

## Cards, tabs, dialogs

- `FlareCard`: `Variant` (`CardVariant.Elevated`), `Elevation` (`int?`, 0-5), `Compact`, `Href`, `OnClick`, `Selectable`, `@bind-Selected`, `Size`. Children: `FlareCardHeader`, `FlareCardMedia`, `FlareCardContent`, `FlareCardActions`, `FlareCardFooter`
- `FlareTabs`: `@bind-ActiveIndex`, `@bind-ActiveKey`, `Lazy` (false), `Placement`, `Variant`, `Overflow`, `HeaderStart`, `HeaderEnd`, `FillHeight`
- `FlareTab`: `Key`, `Label`, `Badge`, `BadgeDot`, `LeadingIcon`, `Disabled`, `Closeable`
- `FlareDialog`: `@bind-Visible`, `Title`, `ActionsContent`, `HeaderContent`, `IconContent`, `Size` (`DialogSize.Md`), `Position`, `ShowCloseButton` (false), `CloseOnEsc`, `CloseOnScrimClick`, `CloseOnNavigation` (all true), `BeforeClose` (`Func<DialogCloseReason, ValueTask<bool>>`), `Draggable`, `Resizable`

`FlareDialogCloseGuard` asks before unsaved edits are discarded. Outside an `EditForm` set `HasUnsavedChanges`, and set `Title`, `Message`, `ConfirmLabel` and `CancelLabel` in German. Close through the dialog's `CloseAsync()`, otherwise the guard is skipped. Guide: `docs/en/dialog-close-guards.md`.

## Feedback

- `FlareAlert`: `Severity` (`AlertSeverity.Info`), `Variant` (`AlertVariant.Filled`), `Title`, `Dismissible`, `OnDismiss`, `NoIcon`
- `FlareEmptyState`: `Title`, `Description`, `IconContent`, `ActionContent`, `Compact`, `HeadingLevel` (3)
- `FlareBusy`: `Busy`, `Label`, `Delay` (250 ms), `MinDuration` (500 ms), `ChildContent` (the covered content)
- `FlareSkeleton`: `Variant` (`SkeletonVariant.Rect`), `Width`, `Height`, `Animation`, `Announce`
- `FlareTooltip`: `Content` or `TooltipContent`, `Placement` (`Placement.Top`), `Delay`, wraps its trigger

## Navigation and menus

- `FlareNavLink`: `Href` (base-relative, without a leading `/`), `Match` (`NavMatchMode.Prefix`; use `Exact` for the start page), `IconContent`, `BadgeContent`, `Disabled`, `Tooltip`
- `FlareMenu`: `Activator` (fragment), `Anchor`, `Activation`, `Dense`, `MaxHeight`, `OnToggle`
- `FlareMenuItem`: `Icon` (`FlareIcon?`), `OnClick`, `Href`, `Disabled`, `Checked`, `Shortcut`, `AutoClose` (true)

## Data grid

`FlareDataGrid<TItem>`:

- Data: `Items`, `ItemsProvider`, `Queryable`, `QuickFilter` (`Func<TItem, bool>`), `RowKey`
- Size: `Height`, `FillHeight`, `PageSize` (0 = no paging), `RowsPerPageOptions`, `Virtual` (`bool?`), `VirtualMode` (`VirtualizationMode.Auto`), `ItemSize` (`float?`, estimated row height), `OverscanCount`, `StickyHeader` (true), `Dense`
- Selection: `SelectionMode` (`None`), `@bind-SelectedItems` (`HashSet<TItem>`), `RowClick`
- Content: `Columns`, `ToolbarContent`, `FooterContent`, `EmptyStateContent`, `RowDetailTemplate`, `Grouping`
- Look: `Striped`, `Hoverable`, `Bordered`, `RowClassFunc`, `TableAriaLabel`
- State: `PersistStateKey`, `OnStateChanged`, `ShowColumnPicker`
- Editing: `EditMode` (`DataGridEditMode`: None, Inline, Batch, Cell) with `Editable` on the columns; `OnRowSaved`, `OnBatchSave`, `OnCellSaved` and their cancel callbacks; `OnCellClick`

`FlareColumn`: `Title`, `Field` (`Func<TItem, object?>`), `Template` (`RenderFragment<TItem>`), `Format`, `Align` (`ColumnAlign`), `Width`, `Sortable`, `Filterable`, `FilterType`, `Resizable`, `Frozen`, `FrozenRight`, `NullText`, `SortComparison`, `Id` (stable key; set it when state is persisted).

## Services

Registered by `AddFlare`, namespace `Flare.Abstractions`.

- `ISnackbarService`: `Show(string text, SnackbarSeverity severity = Normal, int durationMs = 4000, string? actionText = null, Func<Task>? onAction = null, bool showClose = true)`, `Show(string, SnackbarOptions)`, `Remove(Guid)`, `Clear()`
- `IDialogService`: `Task<bool?> ConfirmAsync(title, message, confirmLabel?, cancelLabel?)` (compare with `== true`), `AlertAsync(title, message, closeLabel?)`, `Task<DialogResult> ShowAsync<TComponent>(title?, DialogParameters?, DialogOptions?)`, `ShowSheetAsync<TComponent>(...)`. The shown component receives a cascading `FlareDialogInstance` and calls `CloseAsync(data)` or `CancelAsync()`; the caller reads `result.Cancelled` and `result.GetData<T>()`.
- `IMessageBoxService`: `Task<string?> PromptAsync(title, label, defaultValue, confirmLabel?, cancelLabel?)`, `Task<bool> ConfirmAsync(...)`, `AlertAsync(...)`
- `IThemeService`: `CurrentTheme`, `Themes`, `CurrentPalette`, `Palettes`, `Mode`, `IsDark`, `SetThemeAsync(id)`, `SetPaletteAsync(id)`, `SetModeAsync(ThemeMode)`, `OnThemeChanged` (`Func<Task>`; unsubscribe on dispose)

## Enums

- `FlareSpacing`: None, XXSmall, XSmall, Small, Medium, Large, XLarge, Custom
- `FlareAlignItems`: Default, Stretch, Center, Start, End, Baseline
- `FlareJustifyContent`: Default, Start, End, Center, SpaceBetween, SpaceAround, SpaceEvenly
- `TextAlign`: Default, Start, Left, Center, Right, End, Justify
- `TypographyScale`: Display, Headline, Title, Body and Label, each with Large, Medium, Small (`TitleMedium`)
- `ButtonVariant`: Default, Filled, Outlined, Text, Elevated, Tonal
- `CardVariant`: Filled, Outlined, Text, Elevated, Tonal
- `FlareSize`: Xs, Sm, Md, Lg, Xl
- `DialogSize`: Xs, Sm, Md, Lg, Xl, FullScreen, FullWidth
- `VirtualizationMode`: Auto, ScrollWindow, Virtualize
- `AlertSeverity`: Info, Success, Warning, Error
- `SnackbarSeverity`: Normal, Info, Success, Warning, Error

## Icons

`@using Flare.Icons`. Built-in `FlareIcons` members useful here (selection): Add, ArrowBack, ArrowForward, CalendarToday, Cancel, Check, CheckCircle, ChevronLeft, ChevronRight, Close, ContentCopy, Delete, Description, Download, Edit, Error, ExpandLess, ExpandMore, FilterList, Folder, Home, Info, Menu, MoreHoriz, MoreVert, Palette, Print, Refresh, Remove, Restore, Save, Schedule, Search, Send, Settings, Sort, Star, Table, Tune, Upload, Visibility, VisibilityOff, Warning.

If one is missing, use `new FlareSvgIcon { Data = "<path data>", ViewBox = "..." }` with trusted data only, or add `Flare.Icons.MaterialDesign3.Svg` (inline SVG, trimmed on publish).

Standalone icon: `<FlareIconView Value="FlareIcons.Warning" SizePx="32" Color="FlareColor.Primary"/>`

## Themes and palettes

| Theme class | `ThemeId` | Palettes |
| --- | --- | --- |
| `MaterialDesign3ExpressiveTheme` | `md3-expressive` | `Md3Palettes`: `md3-violet`, `md3-blue`, `md3-green`, `md3-teal`, `md3-orange` |
| `MaterialDesign3Theme` | `md3` | as above |
| `FluentUI2Theme` | `fluent2` | `Fluent2Palettes`: `fluent-blue`, `fluent-teams`, ... |
| `VisualStudioTheme` | `visualstudio` | `vs-blue`, `vs-purple`, `vs-teal`, `vs-green`, `vs-amber` |

In C# use the constants (`FluentUI2Theme.ThemeId`, `Md3Palettes.BlueId`) instead of strings. Own palettes and themes: `docs/en/theme-creation-guide.md`.
