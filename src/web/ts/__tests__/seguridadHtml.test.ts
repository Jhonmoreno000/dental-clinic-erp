import { describe, expect, it } from "vitest";
import { escaparHtml } from "../seguridadHtml.js";

describe("seguridadHtml.escaparHtml", () => {
  it("escapa etiquetas script e inyecciones de eventos para prevenir XSS", () => {
    const malicioso = `<img src="x" onerror='alert("xss")'> & <script>evil()</script>`;
    const seguro = escaparHtml(malicioso);

    expect(seguro).not.toContain("<script>");
    expect(seguro).not.toContain("<img");
    expect(seguro).toBe("&lt;img src=&quot;x&quot; onerror=&#39;alert(&quot;xss&quot;)&#39;&gt; &amp; &lt;script&gt;evil()&lt;/script&gt;");
  });

  it("mantiene intacto texto clinico normal con numeros y puntuacion", () => {
    const texto = "Endodoncia Unirradicular - $420.000 (30/12 09:00)";
    expect(escaparHtml(texto)).toBe(texto);
  });
});
