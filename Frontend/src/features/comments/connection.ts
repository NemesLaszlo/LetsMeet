import { HttpTransportType, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import type { CommentDto, CommentRemovedDto, CommentTransport } from '../../api/generated';

interface Listener {
  onAdded: (comment: CommentDto) => void;
  onRemoved: (removed: CommentRemovedDto) => void;
  /**
   * True: messages arrive from now on, but not those from before. False: the connection was lost, or there was none. It is told again after
   * every try, so asking the server for something then also tells whether the session has ended or the activity is gone.
   */
  onChange: (isLive: boolean) => void;
}

const second = 1000;
const longestPause = 30 * second;

/** Hears about the comments of an activity until the returned function is called. A lost connection is made again, however long it takes. */
export function listen(
  activityId: string,
  transports: CommentTransport[],
  { onAdded, onRemoved, onChange }: Listener,
): () => void {
  const connection = new HubConnectionBuilder()
    .withUrl(new URL('/hubs/comments', location.origin).href, {
      transport: transports.reduce((all, one) => all | HttpTransportType[one], 0) || undefined,
      // Several servers behind a proxy without sticky sessions work only like this, and only with WebSockets.
      skipNegotiation: transports.join() === 'WebSockets',
    })
    // The page says itself when the connection is lost.
    .configureLogging(LogLevel.None)
    .build();
  connection.on('CommentAdded', onAdded);
  connection.on('CommentRemoved', onRemoved);

  let isStopped = false;
  /** Ends what the loop below waits for. */
  let goOn: (() => void) | undefined;
  connection.onclose(() => goOn?.());

  async function run(): Promise<void> {
    for (let failures = 0; !isStopped; failures++) {
      const closed = new Promise<void>((resolve) => (goOn = resolve));
      try {
        await connection.start();
        // The server forgets it with every connection.
        await connection.invoke('JoinActivity', activityId);
        if (isStopped) return;
        failures = 0;
        onChange(true);
        await closed;
      } catch {
        // The library does not tell why. What the page asks after `onChange(false)` does.
      }
      if (isStopped) return;
      onChange(false);
      await connection.stop();
      await pause(failures);
    }
  }

  /** One second, two, four and so on. The random part keeps all pages from coming back at once after a restart of the server. */
  function pause(failures: number): Promise<void> {
    const length = Math.min(longestPause, 2 ** failures * second) * (0.5 + Math.random() / 2);
    return new Promise((resolve) => {
      const timer = setTimeout(resolve, length);
      goOn = () => {
        clearTimeout(timer);
        resolve();
      };
    });
  }

  void run();
  return () => {
    isStopped = true;
    goOn?.();
    void connection.stop();
  };
}
