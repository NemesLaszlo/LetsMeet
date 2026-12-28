import type { Hub } from './hub';

let current: Hub | null = null;

/** From now on the pages of the unit test talk to this one. */
export function connectTo(hub: Hub): void {
  current = hub;
}

/** A WebSocket without a network, which the library of the hub takes instead of the real one. */
export class HubSocket {
  static readonly OPEN = 1;
  readyState = 0;
  binaryType = 'blob';
  onopen?: (event: object) => void;
  onmessage?: (event: { data: string }) => void;
  onclose?: (event: object) => void;
  onerror?: (event: object) => void;
  private line?: ReturnType<Hub['connect']>;

  constructor() {
    queueMicrotask(() => {
      this.readyState = HubSocket.OPEN;
      this.onopen?.({});
      this.line = current?.connect({
        send: (data) => queueMicrotask(() => this.onmessage?.({ data })),
        close: () => this.close(),
      });
    });
  }

  send(text: string): void {
    this.line?.receive(text);
  }

  close(): void {
    if (this.readyState === 3) return;
    this.readyState = 3;
    this.line?.closed();
    queueMicrotask(() => this.onclose?.({ wasClean: true, code: 1000 }));
  }
}
