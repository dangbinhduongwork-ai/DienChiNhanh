export class BridgeError extends Error {
  public readonly field?: string;

  constructor(message: string, field?: string) {
    super(message);
    this.name = 'BridgeError';
    this.field = field;
  }
}

interface RpcResponse<T = unknown> {
  id?: string;
  ok?: boolean;
  data?: T;
  error?: string;
  field?: string;
  event?: string;
  maximized?: boolean;
  info?: unknown;
  payload?: unknown;
}

interface WebView2Bridge {
  postMessage: (message: unknown) => void;
  addEventListener: (type: 'message', listener: (ev: { data: unknown }) => void) => void;
}

declare global {
  interface Window {
    chrome?: {
      webview?: WebView2Bridge;
    };
  }
}

type PendingEntry = {
  resolve: (value: unknown) => void;
  reject: (err: Error) => void;
};

const pending = new Map<string, PendingEntry>();
const eventListeners = new Set<
  (ev: { event: string; maximized?: boolean; info?: unknown; payload?: unknown }) => void
>();
let initialized = false;
let seq = 0;

function ensureInitialized() {
  if (initialized) return;
  initialized = true;

  const webview = window.chrome?.webview;
  if (!webview) return;

  webview.addEventListener('message', (ev) => {
    const payload = (typeof ev.data === 'string' ? JSON.parse(ev.data) : ev.data) as RpcResponse;
    if (!payload) return;

    if (payload.event) {
      for (const listener of eventListeners) {
        listener({
          event: payload.event,
          maximized: payload.maximized,
          info: payload.info,
          payload: payload.payload,
        });
      }
      return;
    }

    if (!payload.id) return;
    const entry = pending.get(payload.id);
    if (!entry) return;
    pending.delete(payload.id);

    if (payload.ok) {
      entry.resolve(payload.data);
    } else {
      entry.reject(new BridgeError(payload.error || 'Lỗi không xác định từ máy chủ cục bộ.', payload.field));
    }
  });
}

export function isWebViewHost(): boolean {
  return Boolean(window.chrome?.webview);
}

export function subscribeHostEvents(
  listener: (ev: { event: string; maximized?: boolean; info?: unknown; payload?: unknown }) => void,
): () => void {
  ensureInitialized();
  eventListeners.add(listener);
  return () => {
    eventListeners.delete(listener);
  };
}

export function invoke<T = unknown>(method: string, params?: Record<string, unknown>): Promise<T> {
  ensureInitialized();

  const webview = window.chrome?.webview;
  if (!webview) {
    return Promise.reject(
      new BridgeError('Ứng dụng đang chạy ngoài môi trường WebView2 Windows.'),
    );
  }

  const id = `rpc_${++seq}_${Date.now()}`;
  return new Promise<T>((resolve, reject) => {
    pending.set(id, {
      resolve: (value) => resolve(value as T),
      reject,
    });
    webview.postMessage({ id, method, params: params ?? {} });
  });
}
