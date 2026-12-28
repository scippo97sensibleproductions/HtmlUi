/** Documentation primitives. One component (or one tight concern) per file;
 *  pages import from this barrel, never from page internals. */
export { CodeBlock, type CodeBlockProps } from './CodeBlock';
export { SectionHeader, PageHeader, type SectionHeaderProps, type PageHeaderProps } from './headings';
export { P, InlineCode, type PProps, type InlineCodeProps } from './prose';
export { Callout, type CalloutProps, type CalloutTone } from './Callout';
export { DataTable, type DataTableProps } from './DataTable';
export { OutcomeStrip, type OutcomeStripProps, type NextStep } from './OutcomeStrip';
export { Procedure, type ProcedureProps } from './Procedure';
export { WrongRight, type WrongRightPair, type WrongRightProps } from './WrongRight';
export { MetroTile, type MetroTileProps } from './MetroTile';
export { QuitDialog, type QuitDialogProps } from './QuitDialog';
export { DocLink, type DocLinkProps } from './DocLink';
