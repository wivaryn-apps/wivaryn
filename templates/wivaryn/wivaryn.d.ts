interface WivarynWindow {
    minimize(): Promise<void>;
    maximize(): Promise<void>;
    restore(): Promise<void>;
    toggleMaximize(): Promise<void>;
    isMaximized(): Promise<boolean>;
    show(): Promise<void>;
    hide(): Promise<void>;
    /** Requests a normal window close, respecting the application's tray policy. */
    close(): Promise<void>;
    beginDrag(): Promise<void>;
}

declare const wivaryn: { readonly window: WivarynWindow };

interface Window {
    readonly wivaryn?: typeof wivaryn;
}
