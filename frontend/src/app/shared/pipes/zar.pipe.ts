import { CurrencyPipe } from '@angular/common';
import { Pipe, PipeTransform } from '@angular/core';

@Pipe({ name: 'zar', standalone: true })
export class ZarPipe implements PipeTransform {
  private readonly currency = new CurrencyPipe('en-ZA');

  transform(value: number | null | undefined): string {
    if (value === null || value === undefined) return 'R 0.00';
    return this.currency.transform(value, 'ZAR', 'symbol', '1.2-2', 'en-ZA') ?? 'R 0.00';
  }
}
