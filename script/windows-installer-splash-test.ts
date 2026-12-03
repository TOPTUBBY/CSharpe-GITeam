import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, it } from 'node:test'

const splashPath = resolve(
  __dirname,
  '../app/static/logos/win32-installer-splash.gif'
)

function readSubBlocks(image: Buffer, start: number) {
  const blocks: Buffer[] = []
  let offset = start
  while (image[offset] !== 0) {
    const length = image[offset++]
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

describe('Windows installer splash', () => {
  it('is 400 by 400 with transparent corners and visible artwork', () => {
    const frame = decodeFirstFrame(readFileSync(splashPath))
    assert.equal(frame.canvasWidth, 400)
    assert.equal(frame.canvasHeight, 400)
    assert.equal(frame.left, 0)
    assert.equal(frame.top, 0)
    assert.equal(frame.width, 400)
    assert.equal(frame.height, 400)
    assert.notEqual(frame.transparentIndex, undefined)

    const corners = [
      frame.pixels[0],
      frame.pixels[frame.width - 1],
      frame.pixels[(frame.height - 1) * frame.width],
      frame.pixels[frame.width * frame.height - 1],
    ]
    assert.deepEqual(
      corners,
      Array(4).fill(frame.transparentIndex),
      'installer splash corners must be transparent'
    )
    assert.ok(
      frame.pixels.some(pixel => pixel !== frame.transparentIndex),
      'installer splash must contain visible artwork'
    )
  })
})
