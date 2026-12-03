import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import {
  shouldShowStartupSplash,
  StartupSplash,
  revealAfterStartupSplash,
} from '../../../src/main-process/startup-splash'

type Listener = () => void

class FakeTimers {
  private nextId = 0
  private readonly tasks = new Map<number, { delay: number; fn: Listener }>()

  public schedule = (fn: Listener, delay: number) => {
    const id = ++this.nextId
    this.tasks.set(id, { delay, fn })
    return id
  }

  public cancel = (id: unknown) => {
    if (typeof id === 'number') {
      this.tasks.delete(id)
    }
  }

  public run(delay: number) {
    for (const [id, task] of this.tasks) {
      if (task.delay === delay) {
        this.tasks.delete(id)
        task.fn()
      }
    }
  }
}

class FakeSplashWindow {
  private readonly listeners = new Map<string, Listener>()
  public readonly webContents = {
    once: (event: string, listener: Listener) => {
      this.listeners.set(event, listener)
    },
    executeJavaScript: () => Promise.resolve(this.imageLoaded),
  }
  public shown = false
  public closed = false
  public closeCount = 0
  public loadedPath: string | undefined
  public loadResult: Promise<void> = Promise.resolve()
  public imageLoaded = true

  public once(event: string, listener: Listener) {
    this.listeners.set(event, listener)
  }

  public emit(event: string) {
    this.listeners.get(event)?.()
  }

  public show() {
    this.shown = true
  }

  public close() {
    this.closeCount++
    this.closed = true
    this.emit('closed')
  }

  public isDestroyed() {
    return this.closed
  }

  public loadFile(path: string) {
    this.loadedPath = path
    return this.loadResult
  }
}

function setup() {
  const window = new FakeSplashWindow()
  const timers = new FakeTimers()
  const splash = new StartupSplash(window, 'startup-splash.html', {
    schedule: timers.schedule,
    cancel: timers.cancel,
  })
  return { window, timers, splash }
}

const flushPromises = () => new Promise(resolve => setImmediate(resolve))

describe('startup splash', () => {
  it('runs only for packaged Windows launches', () => {
    assert.equal(shouldShowStartupSplash(true, true, true), true)
    assert.equal(shouldShowStartupSplash(true, false, true), false)
    assert.equal(shouldShowStartupSplash(true, true, false), false)
    assert.equal(shouldShowStartupSplash(false, true, true), false)
  })

  it('reveals the ready main window only after one three-second playback', async () => {
    const { window, timers, splash } = setup()
    let mainShown = false
    const reveal = revealAfterStartupSplash(splash, () => {
      mainShown = true
    })

    window.emit('ready-to-show')
    await flushPromises()
    await Promise.resolve()
    assert.equal(window.shown, true)
    assert.equal(mainShown, false)

    timers.run(3000)
    await reveal
    assert.equal(mainShown, true)
    assert.equal(window.closed, true)
  })

  it('closes itself after playback when the main window is not ready', async () => {
    const { window, timers, splash } = setup()

    window.emit('ready-to-show')
    await flushPromises()
    timers.run(3000)
    await splash.finished

    assert.equal(window.closed, true)
  })

  it('fails open without displaying a blank window when the GIF is invalid', async () => {
    const { window, splash } = setup()
    window.imageLoaded = false

    window.emit('ready-to-show')
    await flushPromises()
    await splash.finished

    assert.equal(window.shown, false)
    assert.equal(window.closed, true)
  })

  it('does not reveal a main window that was replaced during startup', async () => {
    let mainShown = false

    await revealAfterStartupSplash(
      null,
      () => {
        mainShown = true
      },
      () => false
    )

    assert.equal(mainShown, false)
  })

  it('fails open when splash content cannot load', async () => {
    const { window, splash } = setup()
    let mainShown = false
    const reveal = revealAfterStartupSplash(splash, () => {
      mainShown = true
    })

    window.emit('did-fail-load')
    await reveal
    assert.equal(mainShown, true)
  })

  it('fails open when the splash is closed early', async () => {
    const { window, splash } = setup()
    let mainShown = false
    const reveal = revealAfterStartupSplash(splash, () => {
      mainShown = true
    })

    window.emit('closed')
    await reveal
    assert.equal(mainShown, true)
  })

  it('closes the splash idempotently after the safety timeout', async () => {
    const { window, timers, splash } = setup()

    timers.run(8000)
    await splash.finished
    splash.close()
    splash.close()
    assert.equal(window.closeCount, 1)
  })
})
