namespace ERP.Pessoas.Application.ExclusaoDefinitiva;

/// <summary>Resposta da consulta prévia (D11 da atividade 6.1): só sim ou não, sem a quantidade nem os nomes dos clientes.</summary>
public sealed record ExclusaoDefinitivaDto(bool PossuiClientesComVinculoGuardado);
