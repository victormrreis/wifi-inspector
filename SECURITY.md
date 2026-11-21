# Política de Segurança

## Versões Suportadas

Atualmente, apenas a versão mais recente da série **2.0.x** recebe atualizações e correções de segurança:

| Versão | Suportada |
| :--- | :---: |
| 2.0.x | ✅ Sim |
| < 2.0 | ❌ Não |

## Escopo de Segurança

O **Wi-Fi Inspector** interage diretamente com a API nativa do Windows (`wlanapi.dll`) e processa quadros de gerenciamento 802.11 (*Information Elements* de beacons e probe responses) recebidos do driver Wi-Fi. Consideramos relevantes problemas como:

- Falhas de leitura fora dos limites (*out-of-bounds read*) ou exceções não tratadas no parser de Information Elements (`Services/IeParser.cs`) ou no marshaling de estruturas nativas (`Services/WlanClient.cs`).
- Injeção de XML na geração de perfis WLAN (`WlanClient.CreateProfile`).
- Exposição acidental de credenciais, chaves de rede ou dados sensíveis do usuário.

## Como Reportar uma Vulnerabilidade

**Por favor, não abra uma Issue pública para relatar vulnerabilidades de segurança.**

1. Utilize o recurso [**Private Vulnerability Reporting (Security Advisories)**](https://github.com/victormrreis/wifi-inspector/security/advisories/new) deste repositório no GitHub para enviar o relato de forma confidencial.
2. Inclua no relato:
   - Descrição detalhada da vulnerabilidade e o arquivo/linha afetado.
   - Passos para reproduzir ou *payload* de exemplo (ex.: bytes de um Information Element malformado).
   - Impacto potencial.
3. Você receberá uma confirmação inicial em até **72 horas** e manteremos a comunicação pelo *Security Advisory* até a publicação da correção.
