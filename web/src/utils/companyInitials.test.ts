import { describe, expect, it } from 'vitest';

import { companyInitials } from './companyInitials';

describe('companyInitials', () => {
  it('uses the initials of the first two words', () => {
    expect(companyInitials('Cobalt Owl')).toBe('CO');
    expect(companyInitials('tidewell labs and partners')).toBe('TL');
  });

  it('uses one letter for a one-word company', () => {
    expect(companyInitials('Brightwater')).toBe('B');
  });

  it('skips legal suffixes and separators', () => {
    expect(companyInitials('Acme Inc.')).toBe('A');
    expect(companyInitials('Quillstone, LLC')).toBe('Q');
    expect(companyInitials('Smith & Wesson')).toBe('SW');
    expect(companyInitials('  Red-Hat  ')).toBe('RH');
  });

  it('returns nothing for an empty name', () => {
    expect(companyInitials('   ')).toBe('');
  });
});
