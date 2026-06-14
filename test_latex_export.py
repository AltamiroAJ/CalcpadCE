# Exemplo de uso da função de exportação para LaTeX
# Test script for LaTeX export functionality

from os import path

# Exemplo de código Calcpad simples
calcpad_code = """
# Exemplo de cálculo simples

# Definir variáveis
a = 5
b = 10
c = a + b

# Mostrar resultado
c

# Equação
f(x) = x^2 + 2*x + 1

# Calcular para x = 3
f(3)
"""

# Salvar o código em um arquivo temporário
test_file = "/tmp/test_calcpad.cpd"
with open(test_file, "w") as f:
    f.write(calcpad_code)

print(f"Arquivo de teste criado: {test_file}")
print("Conteúdo:")
print(calcpad_code)
print("\nPara converter para LaTeX, use:")
print(f"  parser.Convert('{test_file}', 'tex')")
print("\nOu pela linha de comando:")
print(f"  calcpad {test_file} tex")
