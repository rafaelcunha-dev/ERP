import { inject } from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';

/** Só letras minúsculas, números e `_`: o nome não consegue mudar a pasta nem o site. */
const NOME_DE_ICONE = /^[a-z0-9_]+$/;

/**
 * Os ícones vêm do próprio ERP, em `icones/<nome>.svg`, copiados no build do pacote
 * `@material-symbols/svg-400` (lista no `angular.json`). O endereço é montado aqui, com um nome
 * conferido, e por isso pode ser marcado como confiável.
 */
export function registrarIcones(): void {
  const registro = inject(MatIconRegistry);
  const sanitizer = inject(DomSanitizer);

  registro.addSvgIconResolver((nome, namespace) =>
    namespace === '' && NOME_DE_ICONE.test(nome)
      ? sanitizer.bypassSecurityTrustResourceUrl(`icones/${nome}.svg`)
      : null,
  );
}
