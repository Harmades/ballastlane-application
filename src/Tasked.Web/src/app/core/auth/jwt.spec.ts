import { tokenExpiry } from './jwt';
import { fakeJwt } from './jwt.testing';

describe('tokenExpiry (TR-F13)', () => {
  it('reads exp in milliseconds without verifying the signature', () => {
    expect(tokenExpiry(fakeJwt({ exp: 1_800_000_000 }))).toBe(1_800_000_000_000);
  });

  it('returns null for malformed tokens or a missing exp', () => {
    expect(tokenExpiry('not-a-jwt')).toBeNull();
    expect(tokenExpiry(fakeJwt({ sub: 'x' }))).toBeNull();
  });
});
