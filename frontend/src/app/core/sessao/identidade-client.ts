import { HttpClient, HttpHeaders, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';

/** Corpo do login e da renovação aceitos, como a API o devolve (ADR 0009, seção 2). */
export interface AcessoConcedido {
  readonly tokenDeAcesso: string;
  /** Data e hora ISO 8601; a conversão fica com o serviço da sessão. */
  readonly tokenDeAcessoExpiraEm: string;
  readonly nomeDoUsuario: string;
  readonly razaoSocialDaEmpresa: string;
}

/** Login ou renovação aceitos: o corpo e o cabeçalho `Date` da resposta, como vieram. */
export interface RespostaDeAcesso {
  readonly acesso: AcessoConcedido;
  /** Cabeçalho `Date` (RFC 9110), ou `null` sem ele; a leitura fica com o serviço da sessão. */
  readonly dataDoServidor: string | null;
}

/** Cabeçalho exigido na renovação e na saída contra CSRF; a API confere só a presença (ADR 0009, seção 3). */
export const CABECALHO_DE_SESSAO = 'X-ERP-Sessao';

const BASE = '/api/identidade';

/**
 * Chamadas às rotas da sessão na API. Só o transporte: não guarda estado, não trata erro e
 * não converte datas. O cookie do token de renovação vai sozinho, porque a página e a API
 * ficam na mesma origem (ADR 0009, seção 5).
 */
@Injectable({ providedIn: 'root' })
export class IdentidadeClient {
  private readonly http = inject(HttpClient);
  private readonly cabecalhoDeSessao = new HttpHeaders({ [CABECALHO_DE_SESSAO]: '1' });

  entrar(email: string, senha: string): Observable<RespostaDeAcesso> {
    return this.http
      .post<AcessoConcedido>(`${BASE}/login`, { email, senha }, { observe: 'response' })
      .pipe(map(comDataDoServidor));
  }

  renovar(): Observable<RespostaDeAcesso> {
    return this.http
      .post<AcessoConcedido>(`${BASE}/renovacao`, null, {
        headers: this.cabecalhoDeSessao,
        observe: 'response',
      })
      .pipe(map(comDataDoServidor));
  }

  sair(): Observable<void> {
    return this.http.post<void>(`${BASE}/saida`, null, { headers: this.cabecalhoDeSessao });
  }
}

/**
 * O corpo de uma resposta aceita sempre vem (ADR 0009, seção 2); a conversão de tipo é a
 * mesma que o `HttpClient` faz quando entrega só o corpo.
 */
function comDataDoServidor(resposta: HttpResponse<AcessoConcedido>): RespostaDeAcesso {
  return {
    acesso: resposta.body as AcessoConcedido,
    dataDoServidor: resposta.headers.get('Date'),
  };
}
