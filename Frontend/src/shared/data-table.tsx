import { Table } from '@mantine/core';
import type { ReactNode } from 'react';
import classes from './data-table.module.css';
import { useIsPhone } from './use-is-phone';

export interface Column<Row> {
  label: string;
  show: (row: Row) => ReactNode;
  /** Numbers and times line up at the end. */
  align?: 'end';
}

interface Props<Row> {
  /** Says what the table holds, for people who do not see the heading next to it. */
  label: string;
  rows: Row[];
  id: (row: Row) => string;
  /** The first one names the row. On a phone it is the heading of the card. */
  columns: [Column<Row>, ...Column<Row>[]];
  /** Buttons or a menu for the row. */
  actions?: (row: Row) => ReactNode;
}

/** Rows with several values: a table, and on a phone a card for each row. */
export function DataTable<Row>({ label, rows, id, columns, actions }: Props<Row>) {
  const isPhone = useIsPhone();
  const [first, ...others] = columns;

  if (isPhone) {
    return (
      <ul className={classes.cards} aria-label={label}>
        {rows.map((row) => (
          <li key={id(row)} className={classes.card}>
            <div className={classes.top}>
              <div className={classes.name}>{first.show(row)}</div>
              {actions && <div className={classes.action}>{actions(row)}</div>}
            </div>
            <dl className={classes.values}>
              {others.map((column) => (
                <div key={column.label}>
                  <dt>{column.label}</dt>
                  <dd>{column.show(row)}</dd>
                </div>
              ))}
            </dl>
          </li>
        ))}
      </ul>
    );
  }

  return (
    <div className={classes.frame}>
      <Table aria-label={label} verticalSpacing="sm" horizontalSpacing="md">
        <Table.Thead>
          <Table.Tr>
            {columns.map((column) => (
              <Table.Th key={column.label} ta={column.align}>
                {column.label}
              </Table.Th>
            ))}
            {actions && <Table.Th ta="end">Actions</Table.Th>}
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {rows.map((row) => (
            <Table.Tr key={id(row)}>
              {columns.map((column) => (
                <Table.Td key={column.label} ta={column.align}>
                  {column.show(row)}
                </Table.Td>
              ))}
              {actions && <Table.Td className={classes.actions}>{actions(row)}</Table.Td>}
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
    </div>
  );
}
