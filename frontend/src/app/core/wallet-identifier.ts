/** Formats a backend-issued 16-digit wallet identifier for display and sharing. */
export function formatWalletIdentifier(identifier: string | null | undefined): string {
  const digits = (identifier ?? '').replace(/\D/g, '');
  if (!/^\d{16}$/.test(digits)) return '';
  return digits.replace(/(\d{4})(?=\d)/g, '$1 ');
}
