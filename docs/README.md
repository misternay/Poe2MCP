# Poe2MCP | ติดตั้งบน Windows x64

[English](README.en.md)

1. เตรียม GameHelper ที่ใช้งานได้ ตัวอ่านอุปกรณ์และ Squire ต้องใช้ Plugins/PoBCompare/PoBCompare.dll รุ่นที่รองรับ เก็บ DLL นี้ไว้ได้โดยไม่ต้องเปิด PoBCompare ในเมนู
2. แตก Poe2MCP.zip ลงในโฟลเดอร์ Plugins ให้ได้ GameHelper/Plugins/Poe2MCP/Poe2MCP.dll ระวังโฟลเดอร์ซ้อนสองชั้น
3. หากใช้ Codex CLI ดับเบิลคลิก Install-MCP.bat ใน Poe2MCP สคริปต์ลงทะเบียนหรืออัปเดตเซิร์ฟเวอร์ชื่อ poe2 สำหรับผู้ใช้ปัจจุบัน เปิดเซสชัน Codex ใหม่ ถ้าย้าย GameHelper ให้รันอีกครั้ง
4. เปิด GameHelper เลือก Reload all plugins เปิด Poe2MCP แล้วเข้าเกม ไม่ต้องติดตั้ง Python หรือ .NET SDK เพิ่มสำหรับชุดพร้อมใช้
5. หากใช้โปรแกรม AI อื่นที่รองรับ stdio ให้ตั้ง command เป็นพาธเต็มของ Server/Poe2MCP.Server.exe โดยไม่ต้องใส่ arguments โปรแกรม AI จะเริ่มเซิร์ฟเวอร์เอง

ถ้าไม่พบ Codex ให้ตรวจว่าเปิด PowerShell แล้วใช้ codex mcp get poe2 ได้หรือไม่ เมื่อติดตั้ง CLI แล้วให้รันไฟล์ BAT ซ้ำ

## การตั้งค่า

ไฟล์ config/settings.json สร้างเมื่อติดตั้งครั้งแรก หากใช้โปรแกรมอื่นสามารถคัดลอก settings.example.json ไปเป็น config/settings.json ได้เอง ปล่อย documents ว่างเพื่อใช้ Documents ของ Windows ตั้ง log เฉพาะหากต้องการอ่านประวัติพื้นที่ ตัวอย่างใช้เครื่องหมาย / เพื่อให้ JSON ถูกต้อง

~~~json
{"documents":"","log":"D:/SteamLibrary/steamapps/common/Path of Exile 2/logs/Client.txt"}
~~~

เมื่ออัปเดต ให้ปิดเซสชัน MCP ที่ใช้ไฟล์ EXE ก่อนแตกทับ แล้วเปิดเซสชันใหม่ เก็บ config/settings.json เดิมไว้ แจกเฉพาะไฟล์ ZIP ต้นฉบับเพื่อไม่ให้ข้อมูลส่วนตัวใน config และ data ติดไปด้วย




## PoBCompare.dll SHA-256

~~~text
462D35BFDF8400FF7A669C68A0A22235AC8FEE9EF38B14F842358C0B5D7C7F2B
682860000A5F204792BAA3A39CE25E913F1A1236CAF99BD6B8B29B04706464F7
~~~

## หน้าปลั๊กอิน

LIVE แสดงสถานะตัวละครและแถบพลัง Equipment แสดงจำนวนกลุ่มข้อมูลที่อ่านได้ SQUIRE / AUTO แสดงชื่อไอเทมเมื่อเปิดแผง Squire ใช้ Manual capture เมื่ออ่านอัตโนมัติไม่ได้ และดูเวลาอัปเดตกับสถานะ Tooltip ใน Diagnostics

## 1. เครื่องที่ติดตั้งแล้ว

1. เปิดเกม เข้าแผนที่หรือ Hideout แล้วเปิด GameHelper และเปิดใช้งาน Poe2MCP ในหน้า Plugins หลังเปลี่ยน DLL ให้กด **Reload all plugins** หนึ่งครั้ง
2. ดูบรรทัด Character และ Loadout ในหน้า Poe2MCP รอประมาณ 3–5 วินาที คำว่า Optional หรือ Waiting ที่บรรทัด Item tooltip หมายถึงกำลังรอไอเทมที่มี Grants Skill เท่านั้น
3. เปิดเซสชัน Codex ใหม่หลังเพิ่ม MCP หรืออัปเดต Server แล้วลองถามตามตัวอย่างด้านล่าง เมื่อเปลี่ยนตัวละครให้ตรวจเลเวลและข้อมูลล่าสุดอีกครั้ง

> เรียก analyze_current_character และ get_live_loadout ตรวจเลเวลกับอายุข้อมูลก่อน แล้วสรุปจุดอ่อนของตัวละครที่กำลังเล่น ถ้าไม่มีข้อมูลสดให้บอกฉันก่อนใช้ Build เก่า

> อ่าน get_live_loadout โดยใช้ section เป็น Gear และ search เป็น Ring 1 สรุปม็อดของแหวนจากค่าที่อ่านได้จริง

> ดู Passive และ Skill แล้วบอกว่ามีรหัสไหนที่ฐานข้อมูลในเครื่องยังไม่รู้จัก

**เช็กผล** ควรเห็น status เป็น recent และ level ตรงกับเกม ตรวจชื่ออุปกรณ์อย่างน้อยหนึ่งช่องในเกมด้วย จำนวน 5/5 หมายถึงตัวอ่านส่งผลครบห้ากลุ่ม บางช่องอาจยังว่างหรืออ่านไม่ได้

## 2. เลือกเครื่องมือให้ตรงกับข้อมูล

| เครื่องมือ | ใช้เมื่อ |
|---|---|
| get_live_character | ตรวจ Level, XP, Life, Mana, ES และเลเวลพื้นที่ |
| get_live_details | อ่านสกิล บัฟ สถานะ Flask และค่าสถานะดิบ แหล่ง items กับ buffsAndActions อาจซ้ำกัน ห้ามบวกสองชุดเข้าด้วยกัน |
| analyze_current_character | ตรวจข้อมูลสด ส่วนต่าง Resistance เทียบเป้าหมาย 75% และสถานะ PoB |
| get_live_squire | ตรวจช่องอุปกรณ์ Companion 6 ช่องและสกิลใน Summon Squire แสดง HP และค่าสถานะเมื่อยืนยันยูนิตของผู้เล่นได้ (owned_match) ค่า unconfirmed หมายถึงยังระบุตัวไม่ได้ เลเวลสกิลเป็นคนละค่ากับเลเวลยูนิต และช่องว่างอาจเกิดจากอ่านไม่ได้ |
| get_live_loadout | เลือก section เป็น summary, Gear, ExtraGear, Skill, Passive หรือ Jewel ใช้ search กรองชื่อช่องหรือค้นป้าย Passive |
| get_hovered_item, get_skills | ดูไอเทมที่มีข้อความ Grants Skill ภาษาอังกฤษล่าสุด ชี้ค้างประมาณหนึ่งวินาที ดู source เพื่อแยกค่าประมาณกับค่าตรวจยืนยัน |
| list_builds, get_character, get_build_stats | ดูรายชื่อและค่าสถานะจากไฟล์ PoB ที่บันทึกไว้ |
| get_equipment, get_build_skills, get_passive_tree | อ่านอุปกรณ์ กลุ่มสกิล และ Passive จาก XML |
| analyze_build, compare_builds | ประเมิน Build ที่บันทึกหรือเทียบไฟล์ before และ after ผลต่างรวมทุกการตั้งค่าที่เปลี่ยน |
| compare_items | เทียบข้อความไอเทมกับช่องใน XML เท่านั้น ไม่คำนวณ DPS |
| value_loot | ใส่ quantities และ budget_divine ใช้ราคาแคช Plugins/LootValue/price_cache.json ตรวจลีก เวลาและรายการ excluded ไม่มีการสแกน Stash |
| get_session_stats | อ่านเหตุการณ์สร้างพื้นที่จาก 8 MiB ท้าย Client.txt ภาษาอังกฤษ จำนวนเหตุการณ์ไม่ใช่จำนวนแผนที่ที่เล่นจบ |

## 3. แบบจำลอง PoB เพิ่มเติม

ใช้เมื่ออยากวิเคราะห์ DPS หรือเทียบ Build และฐานข้อมูลตรงกับเกมเท่านั้น

1. ใน PoB2 นำเข้าตัวละครปัจจุบันทั้ง Passive Tree and Jewels และ Items and Skills เลือกสกิลหลัก ตั้ง Configuration แล้ว Save ลง Documents/Path of Building (PoE2)/Builds
2. หากต้องการไฟล์ซิงก์ เปิด PoBCompare ใน GameHelper เลือก Build เปิด LiveSync และ ExportLiveBuild กด Reload build กลับเข้าเกมแล้วดู Last synced
3. ใส่ build เป็น @PoBCompare เพื่อเลือก Plugins/PoBCompare/config/Live.xml โดยตรง เครื่องมืออ่าน Build ทั่วไปที่เว้นชื่อว่างเลือกไฟล์บันทึกล่าสุดใน Builds ส่วน compare_items ใช้ @PoBCompare เป็นค่าเริ่มต้น
4. ตรวจตัวละครด้วยตนเองแม้เลเวลตรงกัน การตรวจอายุ Live.xml ภายใน 120 วินาทีและเทียบเลเวลใช้ใน analyze_current_character เท่านั้น ช่องที่ซิงก์ไม่สำเร็จอาจคงค่าเก่า
5. หากต้องการเทียบ DPS ให้ทำสำเนา Build เปลี่ยนไอเทมใน PoB เพียงชิ้นเดียว ใช้สกิลและเงื่อนไขเดิม บันทึกแล้วเรียก compare_builds

ระบบค้นหาฐานข้อมูลอ้างอิงที่ Documents/Path of Building Community (PoE2)/Data และ TreeData หากพบ unknown_passive_ids หรือ unknown_gem_ids ให้ยึดรหัสกับค่าดิบในเกม หลีกเลี่ยงการสรุปผล Passive หรือ DPS จากชื่อที่จับคู่ไม่ได้ แม้จับคู่ได้ทุกชื่อก็ยังควรตรวจรุ่นฐานข้อมูล

## 4. ตรวจปัญหาและถอนการเชื่อมต่อ

~~~powershell
Get-ChildItem .\data
codex mcp get poe2
~~~

| อาการ | สิ่งที่ควรตรวจ |
|---|---|
| waiting หรือ expired | เข้าเกม เปิด Poe2MCP แล้วตรวจว่า character.json และ details.json อัปเดต ข้อมูลสดหมดอายุหลัง 5 วินาที |
| waiting_for_readers หรือ section_unavailable | ตรวจบรรทัด Loadout ในปลั๊กอิน รุ่น PoBCompare.dll และเวลา loadout.json ระบบตรวจทุก 1.5 วินาทีและเก็บค่าล่าสุดของแต่ละช่องไว้ระหว่างรอบ |
| ไม่พบ hover.json | ชี้ไอเทมที่มี Grants Skill ขณะเกมอยู่หน้าสุด ผลล่าสุดใช้ได้ 120 วินาที |
| export_status เป็น missing | ไม่มี Live.xml ยังใช้เครื่องมือสดได้ |
| เปิด MCP ไม่ได้ | ตรวจ config/settings.json, ไฟล์ Server/Poe2MCP.Server.exe และพาธจาก codex mcp get poe2 แล้วเปิดเซสชันใหม่ |
| เปลี่ยนเวอร์ชันเกมแล้วค่าผิด | หยุดใช้ค่าที่ผิด ตรวจรุ่น GameHelper และตัวอ่าน เทียบกับหน้าตัวละครในเกมก่อนใช้อีกครั้ง |

การปิด Poe2MCP ใน GameHelper หยุดการส่งข้อมูลและพยายามลบไฟล์สถานะที่สร้างไว้ ส่วน codex mcp remove poe2 ยกเลิกการลงทะเบียนใน Codex โดยไม่ลบไฟล์โปรเจกต์ การเชื่อมต่อใช้ stdio ภายในเครื่อง แต่ผลลัพธ์ที่ AI เรียกอาจถูกส่งไปยังผู้ให้บริการ AI ตามการตั้งค่าของผู้ใช้


## วิธีอ่านอุปกรณ์ Squire

เรียก get_live_squire แล้วตรวจ equipment และสถานะของแต่ละช่อง หากไม่พบของที่สวมอยู่ ให้เปิดหน้า Skills ของ Squire และหน้า Poe2MCP ใน GameHelper กด Manual capture > Weapon > Capture แล้วชี้อาวุธในหน้า Squire ค้าง 2 วินาทีภายใน 20 วินาที ทำซ้ำกับช่องที่ต้องการ อย่าชี้ของตัวละครหลักระหว่างจับข้อมูล

- mapped_slots แสดงช่องที่จับคู่จากการชี้และใช้ติดตามต่อในเซสชันนี้
- manual_captures คือข้อมูลตอนชี้ อาจไม่ใช่ของปัจจุบัน และ MCP จะหยุดแสดงเมื่อเกิน 120 วินาที
- empty_slot หมายถึงช่องที่ตรวจไม่มีไอเทม อาจเป็นคนละช่องกับที่เกมรุ่นปัจจุบันใช้
- หากชี้ผิด ให้กด Manual capture > Clear แล้วจับใหม่ การเปลี่ยนตัวละครหรือโหลดปลั๊กอินใหม่จะล้างการจับคู่

## Squire Auto (ทดลอง)

เปิด Skills แล้วเปิดแผงอุปกรณ์ Squire ค้าง 3 วินาทีโดยไม่ต้องกด Capture ดู Squire Auto ที่หน้า Poe2MCP หรือเรียก get_live_squire แล้วตรวจ panel_status

- visible หมายถึงอ่านจากแผงที่เปิดอยู่ ตรวจชื่ออาวุธให้ตรงกับหน้าจอก่อนใช้ โดยเฉพาะเมื่อมีสองอาวุธ
- last_seen หมายถึงผลรอบก่อนใน panel_equipment เก็บไว้สูงสุด 120 วินาที แยกจากข้อมูลสด
- waiting หมายถึงยังยืนยันแผงไม่ได้ ลอง Manual capture > Weapon > Capture หนึ่งครั้งขณะเปิดแผงเพื่อช่วยจับคู่หน้าต่างในเซสชันนี้ หากยังไม่พบ ให้ใช้ Capture แยกช่องตามวิธีข้างต้น
- reader_unavailable ให้ตรวจ DLL แล้ว Reload all plugins ตัวตรวจใช้ข้อความ Squire ภาษาอังกฤษและอาจไม่รองรับหน้าต่างหรือภาษาบางแบบ

## ?????????????

??? **price_check_item** ??????????????????????????? ?????????????? PoE2 ?????? Ctrl+C ?????????? AI ???????????????????? ?????????? Instant Buyout ??????????????????????????

??????????????????? Poe2MCP ?????? .NET 10 x64 Runtime ????????????????????????????????????? GameHelper ??????????? LootValue ???????????????????? ????????????????????? Trade
