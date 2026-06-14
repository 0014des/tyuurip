import pypdf

pdf_path = r"c:\Users\orz\Desktop\godot program\tyuurip\Tulip-Bubble_2022_rulebook.pdf"
reader = pypdf.PdfReader(pdf_path)
print(f"Total pages: {len(reader.pages)}")

# ページごとのテキストをダンプ
with open(r"c:\Users\orz\Desktop\godot program\tyuurip\scratch\rulebook_text.txt", "w", encoding="utf-8") as f:
    for idx, page in enumerate(reader.pages):
        text = page.extract_text()
        f.write(f"=== PAGE {idx + 1} ===\n")
        f.write(text)
        f.write("\n\n")

print("Finished dumping pdf to rulebook_text.txt")
