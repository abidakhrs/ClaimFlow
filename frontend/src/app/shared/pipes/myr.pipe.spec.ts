import { MyrPipe } from './myr.pipe';

describe('MyrPipe', () => {
  it('formats a number as Malaysian Ringgit', () => {
    const pipe = new MyrPipe();
    expect(pipe.transform(1234.5)).toContain('1');
    expect(pipe.transform(1234.5)).toContain('234');
  });

  it('handles null values', () => {
    const pipe = new MyrPipe();
    expect(pipe.transform(null)).toBe('RM 0.00');
  });
});
