import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatIconRegistry } from '@angular/material/icon';
import { registrarIcones } from './icones';

const SVG =
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 -960 960 960"><path d="M0 0"/></svg>';

describe('registrarIcones', () => {
  let api: HttpTestingController;
  let registro: MatIconRegistry;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(HttpTestingController);
    registro = TestBed.inject(MatIconRegistry);
    TestBed.runInInjectionContext(registrarIcones);
  });

  afterEach(() => {
    api.verify();
  });

  // D3 (7.6) — o ícone vem do próprio ERP, sem o token
  it('busca o ícone em icones/<nome>.svg, sem o cabeçalho Authorization', () => {
    let icone: SVGElement | undefined;
    registro.getNamedSvgIcon('home').subscribe((svg) => (icone = svg));

    const pedido = api.expectOne('icones/home.svg');
    expect(pedido.request.headers.has('Authorization')).toBe(false);
    pedido.flush(SVG);

    expect(icone?.tagName.toLowerCase()).toBe('svg');
  });

  // D3 (7.6) — nome fora da regra ou com namespace não é resolvido
  it('não resolve nomes com caminho, maiúsculas ou namespace', () => {
    const recusados: string[] = [];

    for (const [nome, namespace] of [
      ['../x', ''],
      ['a/b', ''],
      ['Home', ''],
      ['home', 'outro'],
    ]) {
      registro.getNamedSvgIcon(nome, namespace).subscribe({ error: () => recusados.push(nome) });
    }

    expect(recusados).toEqual(['../x', 'a/b', 'Home', 'home']);
  });
});
