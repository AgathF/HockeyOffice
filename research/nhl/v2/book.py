from common import *
import subprocess
sys.path.insert(0,str(NHL))
import workbook_data

def create():
    savejson(WORK/'coaches.json',index('Coaches','staff_id'))
    subprocess.run(['node',str(HERE/'workbook.mjs')],check=True,cwd=NHL)
    workbook_data.WORK=WORK/'workbook'
    workbook_data.OUT=OUTPUT/'exports'/(VERSION+'.xlsx')
    workbook_data.main()
if __name__=='__main__':create()
