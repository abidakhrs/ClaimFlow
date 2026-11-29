import { CurrencyPipe } from '@angular/common';
import { Pipe, PipeTransform } from '@angular/core';

@Pipe({ name: 'myr', standalone: true })
export class MyrPipe implements PipeTransform {
  private readonly currency = new CurrencyPipe('en-MY');

  transform(value: number | null | undefined): string {
    if (value === null || value === undefined) return 'RM 0.00';
    return this.currency.transform(value, 'MYR', 'symbol', '1.2-2', 'en-MY') ?? 'RM 0.00';
  }
}
