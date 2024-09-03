class RouletteRandom {
  constructor() {
    this.serverSeed = ""
    this.lottery = ""
  }

  generateRoll(round) {
    const input = `${this.serverSeed}-${this.lottery}-${round}`
    const hash = HashUtility.sha256(input)
    const roll = parseInt(hash.substring(0, 8), 16) % 15
    return roll
  }
}

class HashUtility {
  static sha256(str) {
    const bytes = Utilities.computeDigest(Utilities.DigestAlgorithm.SHA_256, str)
    
    const hexString = bytes.map(byte => {
      const hex = (byte < 0 ? byte + 256 : byte).toString(16)
      return hex.padStart(2, "0")
    }).join("")
    
    return hexString
  }
}

function main() {
  const ss = SpreadsheetApp.getActiveSpreadsheet()
  const sheet = ss.getSheetByName("rolls")
  
  const random = new RouletteRandom()

  const values = sheet.getDataRange().getValues()

  for(let rowIndex = 1; rowIndex < values.length; rowIndex++) {
    const rowValues = values[rowIndex]
    
    const serverSeed = rowValues[0]
    const lottery = rowValues[1]
    const round = rowValues[2]
    const rolledNumber = rowValues[3]

    const row = rowIndex + 1
    const cell = sheet.getRange(row, 6)

    random.serverSeed = serverSeed
    random.lottery = lottery

    const rolledNumberByThis = random.generateRoll(round)
    const isValid = rolledNumber == rolledNumberByThis
    
    cell.setValue(rolledNumberByThis)
    
    /*
    cell.setFontColor("white")
    cell.setBackground(isValid ? "green" : "red")
    cell.setHorizontalAlignment("center")
    cell.setVerticalAlignment("center")
    */

    if (!isValid) {
      console.log(`number mismatch at row ${rowIndex}`)
    }
  }

  debugger
}
