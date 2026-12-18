import { describe, expect, it } from 'vitest';
import { formatWalletIdentifier } from './wallet-identifier';

describe('formatWalletIdentifier', () => {
  it('groups all 16 digits into four readable groups', () => {
    expect(formatWalletIdentifier('2545846578952546')).toBe('2545 8465 7895 2546');
  });

  it('preserves leading zeroes', () => {
    expect(formatWalletIdentifier('0045846578952546')).toBe('0045 8465 7895 2546');
  });

  it('does not display values that are not exactly 16 digits', () => {
    expect(formatWalletIdentifier('not-a-wallet-id')).toBe('');
    expect(formatWalletIdentifier('123456789012345')).toBe('');
  });
});
