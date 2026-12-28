import type { CommentDto, CommentRemovedDto } from '../api/generated';

/** One message of the protocol ends with this character. */
const end = '\u001e';

/** The wire between a page and the hub: text in both directions. */
interface Wire {
  send: (text: string) => void;
  close: () => void;
}

/**
 * The stand-in for `/hubs/comments`. It speaks the JSON protocol of SignalR, so the pages use the real library. The browser tests connect it
 * to a WebSocket of the browser, the unit tests to one without a network.
 */
export class Hub {
  /** False: every connection is closed at once, as when the server is away. */
  isUp = true;
  private readonly pages = new Map<Wire, string | null>();
  private readonly knows: (activityId: string) => boolean;

  constructor(knows: (activityId: string) => boolean) {
    this.knows = knows;
  }

  /** A page connects. Give what it returns the messages of the page. */
  connect(wire: Wire): { receive: (text: string) => void; closed: () => void } {
    if (this.isUp) this.pages.set(wire, null);
    else wire.close();
    return {
      receive: (text) => {
        for (const message of text.split(end)) if (message) this.answer(wire, JSON.parse(message));
      },
      closed: () => this.pages.delete(wire),
    };
  }

  /** Tells every page of the activity. */
  tell(target: 'CommentAdded' | 'CommentRemoved', message: CommentDto | CommentRemovedDto): void {
    for (const [wire, activityId] of this.pages) {
      if (activityId === message.activityId) say(wire, { type: 1, target, arguments: [message] });
    }
  }

  /** Whether a page of the activity is connected. */
  hears(activityId: string): boolean {
    return [...this.pages.values()].includes(activityId);
  }

  /** Every page loses its connection. */
  drop(): void {
    for (const wire of [...this.pages.keys()]) wire.close();
    this.pages.clear();
  }

  private answer(wire: Wire, message: Partial<Message>): void {
    if (message.protocol) say(wire, {});
    else if (message.type === 6) say(wire, { type: 6 });
    else if (message.target === 'JoinActivity') {
      const activityId = message.arguments![0]!;
      const { invocationId } = message;
      if (this.knows(activityId)) {
        this.pages.set(wire, activityId);
        say(wire, { type: 3, invocationId, result: null });
      } else say(wire, { type: 3, invocationId, error: 'ActivityNotFound' });
    }
  }
}

interface Message {
  protocol: string;
  type: number;
  target: string;
  arguments: string[];
  invocationId: string;
}

function say(wire: Wire, message: object): void {
  wire.send(JSON.stringify(message) + end);
}
