import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { W2ReplicaComponent } from './w2-replica.component';
import { W2Values, blankW2Values } from './w2-values';

@Component({
  imports: [W2ReplicaComponent],
  template: `<app-w2-replica [(values)]="values" />`,
})
class HostComponent {
  readonly values = signal<W2Values>(blankW2Values());
}

describe('W2ReplicaComponent', () => {
  function create() {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    return fixture;
  }

  function type(fixture: ReturnType<typeof create>, id: string, text: string): void {
    const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = text;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  it('shows the Social Security number box as stars that cannot be typed in', () => {
    const element = create().nativeElement as HTMLElement;

    expect(element.textContent).toContain('***-**-****');
    const ssnInputs = Array.from(element.querySelectorAll('input')).filter((i) =>
      /ssn|social/i.test(`${i.id} ${i.name} ${i.getAttribute('aria-label') ?? ''}`),
    );
    expect(ssnInputs).toEqual([]);
  });

  it('passes what the person types back to the page', async () => {
    const fixture = create();

    type(fixture, 'w2-box1', '52000');
    await fixture.whenStable();

    expect(fixture.componentInstance.values().box1).toBe('52000');
  });

  it('shows values it is given so a reading can be checked', async () => {
    const fixture = create();
    fixture.componentInstance.values.set({
      ...blankW2Values(),
      box2: '4000.00',
      ein: '12-3456789',
    });
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector<HTMLInputElement>('#w2-box2')!.value).toBe('4000.00');
    expect(element.querySelector<HTMLInputElement>('#w2-ein')!.value).toBe('12-3456789');
  });
});
