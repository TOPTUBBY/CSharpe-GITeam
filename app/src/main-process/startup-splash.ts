import { BrowserWindow } from 'electron'
import * as path from 'path'

const playbackDurationMs = 3000
const safetyTimeoutMs = 8000

interface IStartupSplashWindow {
  readonly webContents: {
    once(event: 'did-fail-load', listener: () => void): unknown
    executeJavaScript(script: string): Promise<unknown>
  }
  once(event: 'ready-to-show' | 'closed', listener: () => void): unknown
  show(): void
  close(): void
  isDestroyed(): boolean
  loadFile(path: string): Promise<void>
}

interface IStartupSplashTimers {
  readonly schedule: (fn: () => void, delay: number) => unknown
  readonly cancel: (handle: unknown) => void
}

const defaultTimers: IStartupSplashTimers = {
  schedule: (fn, delay) => setTimeout(fn, delay),
  cancel: handle => clearTimeout(handle as NodeJS.Timeout),
}

export class StartupSplash {
  public readonly finished: Promise<void>
  private resolveFinished!: () => void
  private isFinished = false
  private playbackTimer: unknown
  private safetyTimer: unknown
  private isReadyToShow = false
  private isContentReady = false

  public constructor(
    private readonly window: IStartupSplashWindow,
    contentPath: string,
    private readonly timers: IStartupSplashTimers = defaultTimers
  ) {
    this.finished = new Promise(resolve => {
      this.resolveFinished = resolve
    })

    this.window.once('ready-to-show', this.onReadyToShow)
    this.window.once('closed', this.finish)
    this.window.webContents.once('did-fail-load', this.finish)
    this.safetyTimer = this.timers.schedule(this.finish, safetyTimeoutMs)
    void this.window
      .loadFile(contentPath)
      .then(this.onContentLoaded)
      .catch(this.finish)
  }

  private readonly onReadyToShow = () => {
    this.isReadyToShow = true
    this.startPlaybackIfReady()
  }

  private readonly onContentLoaded = async () => {
    const imageLoaded = await this.window.webContents
      .executeJavaScript(
        "document.querySelector('img')?.complete === true && document.querySelector('img')?.naturalWidth === 512"
      )
      .catch(() => false)

    if (imageLoaded !== true) {
      this.finish()
      return
    }

    this.isContentReady = true
    this.startPlaybackIfReady()
  }

  private readonly startPlaybackIfReady = () => {
    if (!this.isReadyToShow || !this.isContentReady) {
      return
    }

    if (this.isFinished || this.window.isDestroyed()) {
      this.finish()
      return
    }

    if (this.safetyTimer !== undefined) {
      this.timers.cancel(this.safetyTimer)
      this.safetyTimer = undefined
    }

    this.window.show()
    this.playbackTimer = this.timers.schedule(this.finish, playbackDurationMs)
  }

  private readonly finish = () => {
    if (this.isFinished) {
      return
    }

    this.isFinished = true
    if (this.playbackTimer !== undefined) {
      this.timers.cancel(this.playbackTimer)
    }
    if (this.safetyTimer !== undefined) {
      this.timers.cancel(this.safetyTimer)
    }
    if (!this.window.isDestroyed()) {
      this.window.close()
    }
    this.resolveFinished()
  }

  public close() {
    this.finish()
  }
}

export function createStartupSplash(): StartupSplash {
  const window = new BrowserWindow({
    width: 512,
    height: 512,
    show: false,
    frame: false,
    resizable: false,
    movable: false,
    minimizable: false,
    maximizable: false,
    fullscreenable: false,
    alwaysOnTop: true,
    skipTaskbar: true,
    autoHideMenuBar: true,
    backgroundColor: '#020611',
    webPreferences: {
      nodeIntegration: false,
      contextIsolation: true,
      sandbox: true,
    },
  })

  return new StartupSplash(
    window,
    path.join(__dirname, 'static', 'startup-splash.html')
  )
}

export function shouldShowStartupSplash(
  isWindows: boolean,
  isPackaged: boolean,
  isProductionCompilation: boolean
): boolean {
  return isWindows && isPackaged && isProductionCompilation
}

export async function revealAfterStartupSplash(
  splash: StartupSplash | null,
  reveal: () => void,
  canReveal: () => boolean = () => true
): Promise<void> {
  if (splash !== null) {
    await splash.finished
    splash.close()
  }
  if (canReveal()) {
    reveal()
  }
}
