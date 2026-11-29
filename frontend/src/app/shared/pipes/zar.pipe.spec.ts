import { ZarPipe } from './zar.pipe';

describe('ZarPipe', () => {
  it('formats a number as South African Rand', () => {
    const pipe = new ZarPipe();
    expect(pipe.transform(1234.5)).toContain('1');
    expect(pipe.transform(1234.5)).toContain('234');
  });

  it('handles null values', () => {
    const pipe = new ZarPipe();
    expect(pipe.transform(null)).toBe('R 0.00');
  });
});
