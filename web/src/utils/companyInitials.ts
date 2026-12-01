// The letters in the square badge of a board card, taken from the company name.

// Legal suffixes say nothing about the company, so "Acme Inc" is "A", not "AI".
const LEGAL_SUFFIXES = new Set(['inc', 'llc', 'ltd', 'co', 'corp', 'gmbh', 'sa', 'srl', 'plc']);

// Two words or more: the initials of the first two ("Cobalt Owl" -> "CO").
// One word: its first letter only ("Brightwater" -> "B"), since "BR" reads as an abbreviation.
export function companyInitials(company: string) {
  const words = company
    .split(/[\s\-&.,]+/)
    .filter((word) => word !== '' && !LEGAL_SUFFIXES.has(word.toLowerCase()));

  return words
    .slice(0, 2)
    .map((word) => word.charAt(0).toUpperCase())
    .join('');
}
