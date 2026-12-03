import assert from 'node:assert/strict'
import { createHash } from 'node:crypto'
import { existsSync, readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, it } from 'node:test'

const splashPath = resolve(__dirname, '../app/static/common/giteam-opening.gif')

function readSubBlocks(image: Buffer, start: number) {
  const blocks: Buffer[] = []
  let offset = start
  while (true) {
    assert.ok(offset < image.length, 'installer splash has truncated GIF data')
    if (image[offset] === 0) {
      break
    }
    const length = image[offset++]
    assert.ok(
      offset + length <= image.length,
      'installer splash has truncated GIF data'
    )
    blocks.push(image.subarray(offset, offset + length))
    offset += length
  }
  return { data: Buffer.concat(blocks), offset: offset + 1 }
}

function decodeLzw(data: Buffer, minimumCodeSize: number, length: number) {
  const clearCode = 1 << minimumCodeSize
  const endCode = clearCode + 1
  let dictionary: number[][] = []
  let codeSize = minimumCodeSize + 1
  let nextCode = endCode + 1
  let bitOffset = 0
  let previous: number[] | undefined
  const pixels: number[] = []

  const reset = () => {
    dictionary = Array.from({ length: clearCode }, (_, index) => [index])
    codeSize = minimumCodeSize + 1
    nextCode = endCode + 1
    previous = undefined
  }
  const readCode = () => {
    let code = 0
    for (let bit = 0; bit < codeSize; bit++) {
      const absoluteBit = bitOffset + bit
      code |= ((data[absoluteBit >> 3] >> (absoluteBit & 7)) & 1) << bit
    }
    bitOffset += codeSize
    return code
  }

  reset()
  while (bitOffset + codeSize <= data.length * 8 && pixels.length < length) {
    const code = readCode()
    if (code === clearCode) {
      reset()
      continue
    }
    if (code === endCode) {
      break
    }

    const entry =
      dictionary[code] ??
      (code === nextCode && previous ? [...previous, previous[0]] : undefined)
    assert.ok(entry, 'installer splash contains invalid GIF LZW data')
    pixels.push(...entry)

    if (previous) {
      dictionary[nextCode++] = [...previous, entry[0]]
      if (nextCode === 1 << codeSize && codeSize < 12) {
        codeSize++
      }
    }
    previous = entry
  }

  assert.ok(pixels.length >= length, 'installer splash frame is incomplete')
  return pixels.slice(0, length)
}

function decodeFirstFrame(image: Buffer) {
  assert.match(image.subarray(0, 6).toString('ascii'), /^GIF8[79]a$/)
  const canvasWidth = image.readUInt16LE(6)
  const canvasHeight = image.readUInt16LE(8)
  const globalTableSize =
    (image[10] & 0x80) !== 0 ? 3 * (1 << ((image[10] & 0x07) + 1)) : 0
  let offset = 13 + globalTableSize
  let transparentIndex: number | undefined

  while (offset < image.length) {
    if (image[offset] === 0x21) {
      const extensionType = image[offset + 1]
      if (extensionType === 0xf9 && image[offset + 2] === 0x04) {
        transparentIndex =
          (image[offset + 3] & 0x01) !== 0 ? image[offset + 6] : undefined
        offset += 8
      } else {
        offset = readSubBlocks(image, offset + 2).offset
      }
      continue
    }

    assert.equal(image[offset], 0x2c, 'installer splash has no image frame')
    const left = image.readUInt16LE(offset + 1)
    const top = image.readUInt16LE(offset + 3)
    const width = image.readUInt16LE(offset + 5)
    const height = image.readUInt16LE(offset + 7)
    const packed = image[offset + 9]
    assert.equal(packed & 0x40, 0, 'interlaced installer GIFs are unsupported')
    offset += 10
    if ((packed & 0x80) !== 0) {
      offset += 3 * (1 << ((packed & 0x07) + 1))
    }
    const minimumCodeSize = image[offset++]
    const compressed = readSubBlocks(image, offset)
    return {
      canvasWidth,
      canvasHeight,
      left,
      top,
      width,
      height,
      transparentIndex,
      pixels: decodeLzw(compressed.data, minimumCodeSize, width * height),
    }
  }

  assert.fail('installer splash has no image frame')
}

function readAnimationMetadata(image: Buffer) {
  const width = image.readUInt16LE(6)
  const height = image.readUInt16LE(8)
  const globalTableSize =
    (image[10] & 0x80) !== 0 ? 3 * (1 << ((image[10] & 0x07) + 1)) : 0
  let offset = 13 + globalTableSize
  let pendingDelay = 0
  let frameCount = 0
  let durationCentiseconds = 0
  let loopCount: number | undefined

  while (offset < image.length && image[offset] !== 0x3b) {
    if (image[offset] === 0x21) {
      const extensionType = image[offset + 1]
      if (extensionType === 0xf9 && image[offset + 2] === 0x04) {
        pendingDelay = image.readUInt16LE(offset + 4)
        offset += 8
        continue
      }

      if (extensionType === 0xff) {
        const identifierLength = image[offset + 2]
        const identifier = image
          .subarray(offset + 3, offset + 3 + identifierLength)
          .toString('ascii')
        const blocks = readSubBlocks(image, offset + 3 + identifierLength)
        if (
          (identifier === 'NETSCAPE2.0' || identifier === 'ANIMEXTS1.0') &&
          blocks.data[0] === 1
        ) {
          loopCount = blocks.data.readUInt16LE(1)
        }
        offset = blocks.offset
        continue
      }

      offset = readSubBlocks(image, offset + 2).offset
      continue
    }

    assert.equal(image[offset], 0x2c, 'installer splash has invalid GIF data')
    const packed = image[offset + 9]
    offset += 10
    if ((packed & 0x80) !== 0) {
      offset += 3 * (1 << ((packed & 0x07) + 1))
    }
    offset++
    offset = readSubBlocks(image, offset).offset
    frameCount++
    durationCentiseconds += pendingDelay
    pendingDelay = 0
  }

  return { width, height, frameCount, durationCentiseconds, loopCount }
}

describe('Windows installer splash', () => {
  it('uses the supplied 512px three-second animation exactly once', () => {
    assert.ok(
      existsSync(splashPath),
      'opening animation must be in packaged static resources'
    )
    const image = readFileSync(splashPath)
    assert.equal(
      createHash('sha256').update(image).digest('hex'),
      '8b9e33f753de66d5066d259b07b41f845073472774acd721e8590a76818792d1',
      'opening animation must exactly match the approved source asset'
    )
    const metadata = readAnimationMetadata(image)
    assert.deepEqual(metadata, {
      width: 512,
      height: 512,
      frameCount: 150,
      durationCentiseconds: 300,
      loopCount: undefined,
    })

    const frame = decodeFirstFrame(image)
    assert.equal(frame.canvasWidth, 512)
    assert.equal(frame.canvasHeight, 512)
    assert.equal(frame.left, 0)
    assert.equal(frame.top, 0)
    assert.equal(frame.width, 512)
    assert.equal(frame.height, 512)
    assert.ok(
      frame.pixels.some(pixel => pixel !== frame.transparentIndex),
      'installer splash must contain visible artwork'
    )
  })
})
