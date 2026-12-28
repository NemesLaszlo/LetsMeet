import { AppError } from '../api/app-error';

/**
 * Gives a file from the server to the browser, which stores it like every download. Ask the server with `parseAs: 'blob'`. Unlike a
 * link to the server, this way the page can say that the server refused or that the file broke off. The file is in memory until it is stored, so
 * it is for files of some megabytes.
 */
export function saveFile(file: Blob, type: string, name: string): void {
  // A proxy can answer with a page of its own, and nobody could open that as this file.
  if (file.type.split(';')[0] !== type) throw new AppError('server');
  const address = URL.createObjectURL(file);
  const link = document.createElement('a');
  link.href = address;
  link.download = name;
  link.click();
  // Safari begins to read the file only after the click.
  setTimeout(() => URL.revokeObjectURL(address), 60_000);
}
