import openpyxl
wb = openpyxl.load_workbook(r'I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\奇观素材核对表.xlsx')
ws = wb.active
print(f"{'编号':>4}  {'深度带':<6}  {'名称':<12}  {'等级':<4} 文件名")
print('-' * 85)
for row in ws.iter_rows(min_row=2, max_row=ws.max_row, values_only=True):
    if row[8] == '实装':
        print(f"{row[7]:>4}  {row[1]:<6}  {row[2]:<12}  {row[3]:<4} {row[0]}")
